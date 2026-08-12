using System;
using System.Reflection;
using NUnit.Framework;
using TryAR.ProblemGeneration;
using UnityEngine;

/// <summary>
/// GeneratedProblemConverter（Assembly-CSharp 側）のテスト。
/// ScenarioData に依存するためリフレクション方式（ADR-7 の使い分けどおり）。
/// </summary>
public class GeneratedProblemConverterTests
{
    private MethodInfo _toScenarioData;
    private ScriptableObject _created;

    [SetUp]
    public void SetUp()
    {
        Type converter = FindType("TryAR.ProblemGeneration.GeneratedProblemConverter");
        _toScenarioData = converter.GetMethod("ToScenarioData", BindingFlags.Public | BindingFlags.Static);
        Assert.NotNull(_toScenarioData);
    }

    [TearDown]
    public void TearDown()
    {
        if (_created != null)
        {
            UnityEngine.Object.DestroyImmediate(_created);
        }
    }

    private object Convert(GeneratedProblemData problem, int scenarioId = 9000)
    {
        object result = _toScenarioData.Invoke(null, new object[] { problem, scenarioId });
        _created = (ScriptableObject)result;
        return result;
    }

    [Test]
    public void ToScenarioData_MapsBasicFields()
    {
        GeneratedProblemData problem = ProblemGenerationTestData.CreateValidProblem();

        object scenario = Convert(problem, 9001);

        Assert.AreEqual(9001, GetField<int>(scenario, "ScenarioId"));
        Assert.AreEqual(problem.problemId, GetField<string>(scenario, "ScenarioName"));
        Assert.AreEqual(problem.problemText, GetField<string>(scenario, "Description"));
        Assert.AreEqual(2, GetField<int>(scenario, "Difficulty"));
        Assert.AreEqual(4, GetField<int>(scenario, "DeviceCount"));
    }

    [Test]
    public void ToScenarioData_MapsDevicesAndConnections()
    {
        object scenario = Convert(ProblemGenerationTestData.CreateValidProblem());

        Array devices = GetField<Array>(scenario, "Devices");
        Assert.AreEqual(4, devices.Length);
        object firstDevice = devices.GetValue(0);
        Assert.AreEqual("sc_1", GetField<string>(firstDevice, "DeviceId"));
        Assert.AreEqual("光コンセント", GetField<string>(firstDevice, "DisplayName"));
        Assert.AreEqual("SC", GetField<object>(firstDevice, "DeviceType").ToString());

        Array connections = GetField<Array>(scenario, "Connections");
        Assert.AreEqual(3, connections.Length);
        object secondConn = connections.GetValue(1);
        Assert.AreEqual("onu_1", GetField<string>(secondConn, "DeviceAId"));
        Assert.AreEqual("uni", GetField<string>(secondConn, "PortAId"));
        Assert.AreEqual("router_1", GetField<string>(secondConn, "DeviceBId"));
        Assert.AreEqual("wan", GetField<string>(secondConn, "PortBId"));
        Assert.AreEqual("LAN", GetField<object>(secondConn, "CableType").ToString());
    }

    [Test]
    public void ToScenarioData_ResultHasStructuredDefinition()
    {
        object scenario = Convert(ProblemGenerationTestData.CreateValidProblem());

        // NetworkExerciseManager が構造化定義を優先する条件
        PropertyInfo prop = scenario.GetType().GetProperty("HasStructuredDefinition");
        Assert.IsTrue((bool)prop.GetValue(scenario));
    }

    [Test]
    public void ToScenarioData_AppendsLearningGoalAndTargetConceptConstraints()
    {
        GeneratedProblemData problem = ProblemGenerationTestData.CreateValidProblem();

        object scenario = Convert(problem);

        Array constraints = GetField<Array>(scenario, "Constraints");
        Assert.AreEqual(3, constraints.Length, "元の制約1 + 学習目標 + 重点概念");

        bool hasGoal = false;
        bool hasTargets = false;
        foreach (object c in constraints)
        {
            string type = GetField<string>(c, "ConstraintType");
            string desc = GetField<string>(c, "Description");
            if (type == "learning_goal" && desc == problem.learningGoal) hasGoal = true;
            if (type == "target_concept" && desc.Contains("port.router_wan")) hasTargets = true;
        }

        Assert.IsTrue(hasGoal, "学習目標が制約に入ること");
        Assert.IsTrue(hasTargets, "重点概念が制約に入ること");
    }

    [Test]
    public void ToScenarioData_InvalidEnumValue_Throws()
    {
        GeneratedProblemData problem = ProblemGenerationTestData.CreateValidProblem();
        problem.scenario.devices[0].deviceType = "Switch";

        TargetInvocationException ex = Assert.Throws<TargetInvocationException>(() => Convert(problem));
        Assert.IsInstanceOf<ArgumentException>(ex.InnerException);
    }

    [Test]
    public void ToScenarioData_NullProblem_Throws()
    {
        TargetInvocationException ex = Assert.Throws<TargetInvocationException>(
            () => _toScenarioData.Invoke(null, new object[] { null, 9000 }));
        Assert.IsInstanceOf<ArgumentNullException>(ex.InnerException);
    }

    private static T GetField<T>(object instance, string fieldName)
    {
        FieldInfo field = instance.GetType().GetField(fieldName);
        Assert.NotNull(field, $"{instance.GetType().Name}.{fieldName} が存在すること");
        return (T)field.GetValue(instance);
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

        Assert.Fail($"型 {fullName} が見つかりません。");
        return null;
    }
}
