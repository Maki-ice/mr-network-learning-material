using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class AIHintScaffoldingPolicyTests
{
    private Type policyType;
    private Type connectionEventType;
    private MethodInfo decideMethod;

    [SetUp]
    public void SetUp()
    {
        policyType = FindType("TryAR.ExerciseManage.AIHintScaffoldingPolicy");
        Assert.NotNull(policyType, "AIHintScaffoldingPolicy must exist in the runtime assembly.");

        Type loggerType = FindType("TryAR.ExerciseManage.ExerciseLogger");
        Assert.NotNull(loggerType, "ExerciseLogger type was not found.");
        connectionEventType = loggerType.GetNestedType("ConnectionEvent", BindingFlags.Public);
        Assert.NotNull(connectionEventType, "ExerciseLogger.ConnectionEvent type was not found.");

        decideMethod = policyType.GetMethod("Decide", BindingFlags.Public | BindingFlags.Static);
        Assert.NotNull(decideMethod, "AIHintScaffoldingPolicy.Decide was not found.");
    }

    [TestCase(1, 1)]
    [TestCase(2, 2)]
    [TestCase(3, 2)]
    [TestCase(4, 3)]
    [TestCase(8, 3)]
    public void Decide_UsesRequestCountForBaseStage(int requestCount, int expectedStage)
    {
        object decision = Decide(requestCount, false, false, false, 0, CreateEventList());

        Assert.AreEqual(expectedStage, Read<int>(decision, "BaseStage"));
        Assert.AreEqual(expectedStage, Read<int>(decision, "Stage"));
    }

    [Test]
    public void Decide_AdvancesOneStageWhenStateDidNotChangeAfterPreviousHint()
    {
        object decision = Decide(2, false, true, false, 0, CreateEventList());

        Assert.AreEqual(2, Read<int>(decision, "BaseStage"));
        Assert.AreEqual(3, Read<int>(decision, "Stage"));
        StringAssert.Contains("接続状態に変化がない", Read<string>(decision, "Reason"));
    }

    [Test]
    public void Decide_DoesNotAdvanceWhenCorrectConnectionsIncreased()
    {
        object decision = Decide(3, false, true, true, 1, CreateEventList());

        Assert.AreEqual(2, Read<int>(decision, "Stage"));
        Assert.AreEqual("正しい接続が1本増加", Read<string>(decision, "ProgressDescription"));
    }

    [Test]
    public void Decide_AdvancesForTwoIncorrectConnectionsOnSameUnorderedPair()
    {
        IList events = CreateEventList(
            Connection("ONU", "Wi-Fiルーター", "incorrect"),
            Connection("Wi-Fiルーター", "ONU", "incorrect"));

        object decision = Decide(1, false, false, false, 0, events);

        Assert.AreEqual(2, Read<int>(decision, "Stage"));
        Assert.AreEqual("ONU ↔ Wi-Fiルーター", Read<string>(decision, "RepeatedIncorrectPair"));
        StringAssert.Contains("誤接続を2回", Read<string>(decision, "Reason"));
    }

    [Test]
    public void Decide_DoesNotCountCorrectOrDisconnectEventsAsRepeatedErrors()
    {
        IList events = CreateEventList(
            Connection("ONU", "Wi-Fiルーター", "correct"),
            Connection("ONU", "Wi-Fiルーター", "correct"),
            Connection("ONU", "Wi-Fiルーター", "incorrect", "DISCONNECT"));

        object decision = Decide(1, false, false, false, 0, events);

        Assert.AreEqual(1, Read<int>(decision, "Stage"));
        Assert.IsEmpty(Read<string>(decision, "RepeatedIncorrectPair"));
    }

    [Test]
    public void Decide_ClearsRepeatedErrorAfterSamePairIsConnectedCorrectly()
    {
        IList events = CreateEventList(
            Connection("ONU", "Wi-Fiルーター", "incorrect"),
            Connection("Wi-Fiルーター", "ONU", "incorrect"),
            Connection("ONU", "Wi-Fiルーター", "correct"));

        object decision = Decide(1, false, false, true, 1, events);

        Assert.AreEqual(1, Read<int>(decision, "Stage"));
        Assert.IsEmpty(Read<string>(decision, "RepeatedIncorrectPair"));
    }

    [Test]
    public void Decide_ReturnsCompletedDecisionWithoutScaffolding()
    {
        object decision = Decide(6, true, true, false, 0, CreateEventList());

        Assert.IsTrue(Read<bool>(decision, "IsCompleted"));
        Assert.AreEqual(0, Read<int>(decision, "Stage"));
        Assert.AreEqual("演習完了", Read<string>(decision, "Reason"));
    }

    [Test]
    public void BuildControlBlock_IncludesAdaptiveDecisionAndDisclosureRule()
    {
        IList events = CreateEventList(
            Connection("ONU", "Wi-Fiルーター", "incorrect"),
            Connection("Wi-Fiルーター", "ONU", "incorrect"));
        object decision = Decide(2, false, true, true, 0, events);

        string block = BuildControlBlock(decision);

        StringAssert.Contains("## 今回のヒント制御", block);
        StringAssert.Contains("基本段階: 2", block);
        StringAssert.Contains("適応後段階: 3", block);
        StringAssert.Contains("段階を進めた理由: 同じ機器ペアで誤接続を2回検出", block);
        StringAssert.Contains("今回の対象: ONU ↔ Wi-Fiルーター", block);
        StringAssert.Contains("前回からの進展: 接続状態に変化あり", block);
        StringAssert.Contains("機器、ポート、ケーブル、理由", block);
    }

    [Test]
    public void BuildControlBlock_StageOneForbidsPartnerPortAndCableAnswers()
    {
        object decision = Decide(1, false, false, false, 0, CreateEventList());

        string block = BuildControlBlock(decision);

        StringAssert.Contains("適応後段階: 1", block);
        StringAssert.Contains("接続相手、ポート、正解ケーブルは開示しない", block);
    }

    [Test]
    public void AIHintManagerBuildUserPrompt_UsesStageOneControlWithoutLegacyScaffolding()
    {
        string prompt = BuildManagerPrompt(1, 0, 0, false);

        StringAssert.Contains("## 今回のヒント制御", prompt);
        StringAssert.Contains("適応後段階: 1", prompt);
        StringAssert.DoesNotContain("スキャフォールディング指示", prompt);
    }

    [Test]
    public void AIHintManagerBuildUserPrompt_UsesStageThreeAfterFourthRequest()
    {
        string prompt = BuildManagerPrompt(4, 1, 1, false);

        StringAssert.Contains("基本段階: 3", prompt);
        StringAssert.Contains("適応後段階: 3", prompt);
        StringAssert.Contains("機器、ポート、ケーブル、理由", prompt);
    }

    private object Decide(
        int requestCount,
        bool isCompleted,
        bool hasPreviousHint,
        bool stateChanged,
        int correctProgress,
        IList events)
    {
        return decideMethod.Invoke(null, new object[]
        {
            requestCount,
            isCompleted,
            hasPreviousHint,
            stateChanged,
            correctProgress,
            events
        });
    }

    private string BuildControlBlock(object decision)
    {
        MethodInfo method = policyType.GetMethod("BuildControlBlock", BindingFlags.Public | BindingFlags.Static);
        Assert.NotNull(method, "AIHintScaffoldingPolicy.BuildControlBlock was not found.");
        return (string)method.Invoke(null, new[] { decision });
    }

    private static string BuildManagerPrompt(
        int requestCount,
        int connectionCount,
        int correctConnectionCount,
        bool isCompleted)
    {
        Type managerType = FindType("TryAR.ExerciseManage.AIHintManager");
        Type exerciseManagerType = FindType("NetworkExerciseManager");
        Assert.NotNull(managerType, "AIHintManager type was not found.");
        Assert.NotNull(exerciseManagerType, "NetworkExerciseManager type was not found.");

        var exerciseObject = new GameObject("AIHintPolicyTestExerciseManager");
        var hintObject = new GameObject("AIHintPolicyTestHintManager");
        try
        {
            Component exerciseManager = exerciseObject.AddComponent(exerciseManagerType);
            Component hintManager = hintObject.AddComponent(managerType);
            SetPrivateField(hintManager, "_exerciseManager", exerciseManager);
            SetPrivateField(hintManager, "_exerciseDescription", "テスト演習");
            SetPrivateField(hintManager, "_deviceDescription", "テスト機器説明");
            SetPrivateField(hintManager, "_hintRequestCount", requestCount);
            SetPrivateField(hintManager, "_lastHintConnectionCount", correctConnectionCount);
            SetPrivateField(hintManager, "_lastHintTotalConnections", connectionCount);

            MethodInfo buildMethod = managerType.GetMethod(
                "BuildUserPrompt",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.NotNull(buildMethod, "AIHintManager.BuildUserPrompt was not found.");
            return (string)buildMethod.Invoke(hintManager, new object[]
            {
                "@startuml\n@enduml",
                "@startuml\n@enduml",
                connectionCount,
                correctConnectionCount,
                3,
                isCompleted
            });
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(hintObject);
            UnityEngine.Object.DestroyImmediate(exerciseObject);
        }
    }

    private IList CreateEventList(params object[] events)
    {
        Type listType = typeof(System.Collections.Generic.List<>).MakeGenericType(connectionEventType);
        var list = (IList)Activator.CreateInstance(listType);
        foreach (object connectionEvent in events)
        {
            list.Add(connectionEvent);
        }

        return list;
    }

    private object Connection(string deviceA, string deviceB, string result, string eventType = "CONNECT")
    {
        object connectionEvent = Activator.CreateInstance(connectionEventType);
        SetField(connectionEvent, "eventType", eventType);
        SetField(connectionEvent, "deviceA", deviceA);
        SetField(connectionEvent, "deviceB", deviceB);
        SetField(connectionEvent, "connectionResult", result);
        return connectionEvent;
    }

    private static T Read<T>(object instance, string propertyName)
    {
        PropertyInfo property = instance.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);
        Assert.NotNull(property, $"{propertyName} property was not found.");
        return (T)property.GetValue(instance);
    }

    private static void SetField(object instance, string fieldName, object value)
    {
        FieldInfo field = instance.GetType().GetField(fieldName, BindingFlags.Public | BindingFlags.Instance);
        Assert.NotNull(field, $"{fieldName} field was not found.");
        field.SetValue(instance, value);
    }

    private static void SetPrivateField(object instance, string fieldName, object value)
    {
        FieldInfo field = instance.GetType().GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.NotNull(field, $"{fieldName} private field was not found.");
        field.SetValue(instance, value);
    }

    private static Type FindType(string fullName)
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type type = assembly.GetType(fullName);
            if (type != null)
            {
                return type;
            }
        }

        return null;
    }
}
