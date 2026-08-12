using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using UnityEngine;

public class AIFeedbackEvidenceBuilderTests
{
    private Type _sessionType;
    private Type _connectionEventType;
    private Type _builderType;

    [SetUp]
    public void SetUp()
    {
        _sessionType = FindType("TryAR.ExerciseManage.ExerciseLogger+ExerciseSession");
        _connectionEventType = FindType("TryAR.ExerciseManage.ExerciseLogger+ConnectionEvent");
        _builderType = FindType("TryAR.ExerciseManage.AIFeedbackEvidenceBuilder");

        Assert.NotNull(_sessionType);
        Assert.NotNull(_connectionEventType);
        Assert.NotNull(_builderType, "AIFeedbackEvidenceBuilder must exist before evidence can be generated.");
    }

    [Test]
    public void Build_IgnoresCorrectReconnectsAndPrioritizesWrongCable()
    {
        object session = CreateSession(false, 1, 3);
        AddConnectionEvent(session, "CONNECT", "ONU", "UNI", "Wi-FiRouter", "WAN", "LAN", "correct", "");
        AddConnectionEvent(session, "CONNECT", "ONU", "UNI", "Wi-FiRouter", "WAN", "LAN", "correct", "");
        AddConnectionEvent(session, "CONNECT", "PC", "LAN", "Wi-FiRouter", "WAN", "LAN", "incorrect", "wrong_router_port");
        AddConnectionEvent(session, "CONNECT", "SC", "OpticalFiber", "ONU", "OpticalFiber", "LAN", "incorrect", "wrong_cable_type");

        object evidence = InvokeBuild(session);

        Assert.AreEqual("wrong_cable_type", GetProperty<string>(evidence, "ErrorType"));
        Assert.AreEqual(1, GetProperty<int>(evidence, "FailureCount"));
        StringAssert.Contains("SC", GetProperty<string>(evidence, "ObservedFact"));
        StringAssert.Contains("LAN", GetProperty<string>(evidence, "ObservedFact"));
    }

    [TestCase("wrong_cable_type", "信号", "対応表", "理由")]
    [TestCase("wrong_router_port", "WAN", "模式図", "役割")]
    [TestCase("wrong_device_pair", "機器の役割", "信号の流れ順", "前後関係")]
    public void Build_MapsErrorToWholeLearningGuidance(
        string errorType,
        string themeFragment,
        string methodFragment,
        string goalFragment)
    {
        object session = CreateSession(false, 1, 3);
        AddConnectionEvent(
            session,
            "CONNECT",
            "ONU",
            "UNI",
            "Wi-FiRouter",
            "WAN",
            "LAN",
            "incorrect",
            errorType);

        object evidence = InvokeBuild(session);

        AssertContains(themeFragment, GetProperty<string>(evidence, "LearningTheme"));
        AssertContains(methodFragment, GetProperty<string>(evidence, "StudyMethod"));
        AssertContains(goalFragment, GetProperty<string>(evidence, "LearningGoal"));
        string correctKnowledge = GetProperty<string>(evidence, "CorrectKnowledge");
        Assert.NotNull(correctKnowledge);
        StringAssert.IsMatch("信号|役割|接続", correctKnowledge);
    }

    [Test]
    public void Build_UsesCompletedSessionAsAchievementWhenNoCorrectEventExists()
    {
        object session = CreateSession(true, 3, 3);

        object evidence = InvokeBuild(session);

        AssertContains(
            "必要な接続をすべて完成",
            GetProperty<string>(evidence, "ConfirmedAchievement"));
    }

    [Test]
    public void Build_MarksRepeatedPartialConnectionsAsPossibleOperationDifficulty()
    {
        object session = CreateSession(false, 0, 3);
        AddConnectionEvent(session, "PARTIAL_CONNECT", "ONU", "UNI", "", "", "LAN", "", "");
        AddConnectionEvent(session, "PARTIAL_CONNECT", "ONU", "UNI", "", "", "LAN", "", "");

        object evidence = InvokeBuild(session);

        Assert.IsTrue(GetProperty<bool>(evidence, "MayBeOperationDifficulty"));
        Assert.IsTrue(string.IsNullOrEmpty(GetProperty<string>(evidence, "ErrorType")));
    }

    [Test]
    public void FeedbackManagerBuildPromptUsesDeterministicEvidence()
    {
        Type managerType = FindType("TryAR.ExerciseManage.AIFeedbackManager");
        Assert.NotNull(managerType);

        MethodInfo method = managerType.GetMethod(
            "BuildFeedbackPrompt",
            BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.NotNull(method);
        Assert.AreEqual(3, method.GetParameters().Length);
        Assert.AreEqual("AIFeedbackEvidence", method.GetParameters()[2].ParameterType.Name);
    }

    [Test]
    public void FeedbackSystemPromptRequiresLearningSectionsAndHidesClassifications()
    {
        string promptPath = Path.Combine(
            Application.dataPath,
            "StreamingAssets",
            "AIHintConfig",
            "feedback_system_prompt.txt");
        string prompt = File.ReadAllText(promptPath, Encoding.UTF8);

        StringAssert.Contains("【できたこと】", prompt);
        StringAssert.Contains("【振り返り】", prompt);
        StringAssert.Contains("【今後の学習】", prompt);
        StringAssert.Contains("分類名", prompt);
        StringAssert.Contains("次回の演習操作を指示するのではなく", prompt);
    }

    [Test]
    public void FeedbackManagerFallbackPromptUsesTheSameLearningSections()
    {
        Type managerType = FindType("TryAR.ExerciseManage.AIFeedbackManager");
        Assert.NotNull(managerType);
        var gameObject = new GameObject("AIFeedbackManagerTest");

        try
        {
            Component manager = gameObject.AddComponent(managerType);
            FieldInfo field = managerType.GetField(
                "_fallbackSystemPrompt",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field);
            string fallback = (string)field.GetValue(manager);

            AssertContains("【できたこと】", fallback);
            AssertContains("【振り返り】", fallback);
            AssertContains("【今後の学習】", fallback);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(gameObject);
        }
    }

    private object CreateSession(bool completed, int correctCount, int requiredCount)
    {
        object session = Activator.CreateInstance(_sessionType);
        SetField(session, "isCompleted", completed);
        SetField(session, "correctConnectionCount", correctCount);
        SetField(session, "totalRequiredConnections", requiredCount);
        return session;
    }

    private void AddConnectionEvent(
        object session,
        string eventType,
        string deviceA,
        string portA,
        string deviceB,
        string portB,
        string cableType,
        string connectionResult,
        string errorType)
    {
        object connectionEvent = Activator.CreateInstance(_connectionEventType);
        SetField(connectionEvent, "eventType", eventType);
        SetField(connectionEvent, "deviceA", deviceA);
        SetField(connectionEvent, "portA", portA);
        SetField(connectionEvent, "deviceB", deviceB);
        SetField(connectionEvent, "portB", portB);
        SetField(connectionEvent, "cableType", cableType);
        SetField(connectionEvent, "connectionResult", connectionResult);
        SetField(connectionEvent, "errorType", errorType);

        IList events = (IList)GetField(session, "connectionEvents");
        events.Add(connectionEvent);
    }

    private object InvokeBuild(object session)
    {
        MethodInfo build = _builderType.GetMethod("Build", BindingFlags.Public | BindingFlags.Static);
        Assert.NotNull(build);
        return build.Invoke(null, new[] { session });
    }

    private static T GetProperty<T>(object target, string name)
    {
        PropertyInfo property = target.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
        Assert.NotNull(property, $"Missing property: {name}");
        return (T)property.GetValue(target);
    }

    private static void AssertContains(string expected, string actual)
    {
        Assert.NotNull(actual);
        StringAssert.Contains(expected, actual);
    }

    private static object GetField(object target, string name)
    {
        FieldInfo field = target.GetType().GetField(name, BindingFlags.Public | BindingFlags.Instance);
        Assert.NotNull(field, $"Missing field: {name}");
        return field.GetValue(target);
    }

    private static void SetField(object target, string name, object value)
    {
        FieldInfo field = target.GetType().GetField(name, BindingFlags.Public | BindingFlags.Instance);
        Assert.NotNull(field, $"Missing field: {name}");
        field.SetValue(target, value);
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
