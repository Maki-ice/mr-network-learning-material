using NUnit.Framework;
using TryAR.Learning;
using TryAR.ProblemGeneration;

public class GeneratedProblemValidatorTests
{
    private GeneratedProblemValidator _validator;
    private ConceptMapData _map;

    [SetUp]
    public void SetUp()
    {
        _validator = new GeneratedProblemValidator();
        _map = LearningTestData.CreateMinimalMap();
        // 標準問題の targetConcepts をマップに揃える
        _map.concepts.Add(LearningTestData.CreateConcept("port.router_lan", "port", true, "wrong_router_port"));
        _map.concepts.Add(LearningTestData.CreateConcept("cable.lan_role", "cable", true, "wrong_cable_type"));
    }

    private ProblemValidationResult Validate(GeneratedProblemData problem)
    {
        return _validator.Validate(problem, _map);
    }

    [Test]
    public void Validate_StandardProblem_Passes()
    {
        ProblemValidationResult result = Validate(ProblemGenerationTestData.CreateValidProblem());

        Assert.IsTrue(result.IsValid, string.Join(" / ", result.Errors));
    }

    // --- 段階1: 構文 ---

    [Test]
    public void Validate_NullProblem_Fails()
    {
        Assert.IsFalse(_validator.Validate(null, _map).IsValid);
    }

    [Test]
    public void Validate_WrongSchemaVersion_Fails()
    {
        var problem = ProblemGenerationTestData.CreateValidProblem();
        problem.schemaVersion = "2.0";

        Assert.IsFalse(Validate(problem).IsValid);
    }

    [Test]
    public void Validate_TooManyTargetConcepts_Fails()
    {
        var problem = ProblemGenerationTestData.CreateValidProblem();
        problem.targetConcepts.AddRange(new[] { "cable.lan_role", "connection.sc_onu" });

        Assert.IsFalse(Validate(problem).IsValid);
    }

    [Test]
    public void Validate_EmptyConnections_Fails()
    {
        var problem = ProblemGenerationTestData.CreateValidProblem();
        problem.scenario.connections.Clear();

        Assert.IsFalse(Validate(problem).IsValid);
    }

    // --- 段階2: 語彙 ---

    [Test]
    public void Validate_UnknownDeviceType_Fails()
    {
        var problem = ProblemGenerationTestData.CreateValidProblem();
        problem.scenario.devices[0].deviceType = "Switch";

        Assert.IsFalse(Validate(problem).IsValid);
    }

    [Test]
    public void Validate_UnknownPortId_Fails()
    {
        var problem = ProblemGenerationTestData.CreateValidProblem();
        problem.scenario.connections[0].portAId = "eth0";

        Assert.IsFalse(Validate(problem).IsValid);
    }

    [Test]
    public void Validate_TargetConceptNotInMap_Fails()
    {
        var problem = ProblemGenerationTestData.CreateValidProblem();
        problem.targetConcepts[0] = "device.hub_role";

        Assert.IsFalse(Validate(problem).IsValid);
    }

    [Test]
    public void Validate_WithoutConceptMap_SkipsConceptExistenceCheck()
    {
        var problem = ProblemGenerationTestData.CreateValidProblem();

        ProblemValidationResult result = _validator.Validate(problem, null);

        Assert.IsTrue(result.IsValid, string.Join(" / ", result.Errors));
    }

    [Test]
    public void Validate_DifficultyOutOfRange_Fails()
    {
        var problem = ProblemGenerationTestData.CreateValidProblem();
        problem.difficulty = 6;

        Assert.IsFalse(Validate(problem).IsValid);
    }

    // --- 段階3: 構成の整合 ---

    [Test]
    public void Validate_ConnectionToUnknownDevice_Fails()
    {
        var problem = ProblemGenerationTestData.CreateValidProblem();
        problem.scenario.connections[0].deviceBId = "onu_2";

        Assert.IsFalse(Validate(problem).IsValid);
    }

    [Test]
    public void Validate_SelfConnection_Fails()
    {
        var problem = ProblemGenerationTestData.CreateValidProblem();
        problem.scenario.connections[0].deviceBId = "sc_1";

        Assert.IsFalse(Validate(problem).IsValid);
    }

    [Test]
    public void Validate_PortOnWrongDeviceType_Fails()
    {
        var problem = ProblemGenerationTestData.CreateValidProblem();
        // PC に wan ポートは無い
        problem.scenario.connections[2].portBId = "wan";

        Assert.IsFalse(Validate(problem).IsValid);
    }

    [Test]
    public void Validate_OpticalCableOnLanPorts_Fails()
    {
        var problem = ProblemGenerationTestData.CreateValidProblem();
        problem.scenario.connections[1].cableType = "Optical";

        Assert.IsFalse(Validate(problem).IsValid);
    }

    [Test]
    public void Validate_LanCableOnOpticalPort_Fails()
    {
        var problem = ProblemGenerationTestData.CreateValidProblem();
        problem.scenario.connections[0].cableType = "LAN";

        Assert.IsFalse(Validate(problem).IsValid);
    }

    [Test]
    public void Validate_SamePortUsedTwice_Fails()
    {
        var problem = ProblemGenerationTestData.CreateValidProblem();
        // router_1:wan は接続2で使用済み → lan1 を wan に変えると多重使用
        problem.scenario.connections[2].portAId = "wan";

        Assert.IsFalse(Validate(problem).IsValid);
    }

    // --- 段階4: 物理制約・出題妥当性 ---

    [Test]
    public void Validate_DuplicateDeviceType_Fails()
    {
        var problem = ProblemGenerationTestData.CreateValidProblem();
        problem.scenario.devices.Add(new GeneratedDevice { deviceId = "pc_2", displayName = "PC2", deviceType = "PC" });

        Assert.IsFalse(Validate(problem).IsValid);
    }

    [Test]
    public void Validate_TargetConceptNotAppearing_Fails()
    {
        var problem = ProblemGenerationTestData.CreateValidProblem();
        // connection.sc_onu を重点にしたのに SC—ONU 接続を消す
        problem.targetConcepts = new System.Collections.Generic.List<string> { "connection.sc_onu" };
        problem.scenario.connections.RemoveAt(0);

        ProblemValidationResult result = Validate(problem);

        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Exists(e => e.Contains("connection.sc_onu")));
    }

    [Test]
    public void Validate_ErrorMessagesAreSpecific()
    {
        var problem = ProblemGenerationTestData.CreateValidProblem();
        problem.scenario.devices[0].deviceType = "Switch";

        ProblemValidationResult result = Validate(problem);

        // エラー文は再生成プロンプトに使うため、値そのものが含まれること
        Assert.IsTrue(result.Errors.Exists(e => e.Contains("Switch")), string.Join(" / ", result.Errors));
    }
}
