using NUnit.Framework;
using TryAR.ProblemGeneration;

public class GenerationPromptAndParserTests
{
    private static GenerationRequest CreateRequest()
    {
        return new GenerationRequest
        {
            learnerId = "P003",
            mapId = "home_network_v0_1",
            targetConceptIds = new System.Collections.Generic.List<string> { "port.router_wan", "port.router_lan" },
            maintainConceptIds = new System.Collections.Generic.List<string> { "cable.lan_role" },
            difficulty = 2,
            connectionCount = 3
        };
    }

    /// <summary>検証を通る最小の応答 JSON（ProblemGenerationTestData.CreateValidProblem と同構成）。</summary>
    public const string ValidResponseJson = @"{
        ""schemaVersion"": ""1.0"",
        ""problemId"": ""gen_20260705_120000_P003_01"",
        ""generatedAt"": ""2026-07-05 12:00:00"",
        ""learnerId"": ""P003"",
        ""targetConcepts"": [""port.router_wan"", ""port.router_lan""],
        ""maintainConcepts"": [""cable.lan_role""],
        ""difficulty"": 2,
        ""problemText"": ""家のネットワークを完成させましょう。"",
        ""learningGoal"": ""ルーターのWANとLANの区別ができる。"",
        ""scenario"": {
            ""devices"": [
                { ""deviceId"": ""sc_1"", ""displayName"": ""光コンセント"", ""deviceType"": ""SC"" },
                { ""deviceId"": ""onu_1"", ""displayName"": ""ONU"", ""deviceType"": ""ONU"" },
                { ""deviceId"": ""router_1"", ""displayName"": ""ルーター"", ""deviceType"": ""Router"" },
                { ""deviceId"": ""pc_1"", ""displayName"": ""パソコン"", ""deviceType"": ""PC"" }
            ],
            ""connections"": [
                { ""deviceAId"": ""sc_1"", ""portAId"": ""opticalfiber"", ""deviceBId"": ""onu_1"", ""portBId"": ""opticalfiber"", ""cableType"": ""Optical"" },
                { ""deviceAId"": ""onu_1"", ""portAId"": ""uni"", ""deviceBId"": ""router_1"", ""portBId"": ""wan"", ""cableType"": ""LAN"" },
                { ""deviceAId"": ""router_1"", ""portAId"": ""lan1"", ""deviceBId"": ""pc_1"", ""portBId"": ""lan1"", ""cableType"": ""LAN"" }
            ],
            ""constraints"": []
        },
        ""plantUml"": ""@startuml\n@enduml""
    }";

    // --- GenerationPromptBuilder ---

    [Test]
    public void BuildUserPrompt_ContainsAllConditions()
    {
        string prompt = GenerationPromptBuilder.BuildUserPrompt(CreateRequest());

        StringAssert.Contains("対象学習者: P003", prompt);
        StringAssert.Contains("重点概念: port.router_wan, port.router_lan", prompt);
        StringAssert.Contains("維持する概念: cable.lan_role", prompt);
        StringAssert.Contains("難易度: 2", prompt);
        StringAssert.Contains("接続本数: 3", prompt);
    }

    [Test]
    public void BuildUserPrompt_EmptyMaintainConcepts_ShowsPlaceholder()
    {
        GenerationRequest request = CreateRequest();
        request.maintainConceptIds.Clear();

        StringAssert.Contains("維持する概念: （指定なし）", GenerationPromptBuilder.BuildUserPrompt(request));
    }

    [Test]
    public void BuildRetryUserPrompt_ContainsConditionsAndErrors()
    {
        string prompt = GenerationPromptBuilder.BuildRetryUserPrompt(
            CreateRequest(), new[] { "deviceType 'Switch' は使用不可です。" });

        StringAssert.Contains("対象学習者: P003", prompt);
        StringAssert.Contains("検証に不合格", prompt);
        StringAssert.Contains("Switch", prompt);
    }

    // --- GeneratedProblemParser ---

    [Test]
    public void TryParse_PlainJson_Succeeds()
    {
        ProblemParseResult result = GeneratedProblemParser.TryParse(ValidResponseJson);

        Assert.IsTrue(result.Success, result.Error);
        Assert.AreEqual("gen_20260705_120000_P003_01", result.Problem.problemId);
        Assert.AreEqual(3, result.Problem.scenario.connections.Count);
    }

    [Test]
    public void TryParse_JsonInCodeFence_Succeeds()
    {
        string fenced = "```json\n" + ValidResponseJson + "\n```";

        ProblemParseResult result = GeneratedProblemParser.TryParse(fenced);

        Assert.IsTrue(result.Success, result.Error);
    }

    [Test]
    public void TryParse_JsonWithLeadingProse_Succeeds()
    {
        string withProse = "以下が生成した問題です。\n" + ValidResponseJson;

        ProblemParseResult result = GeneratedProblemParser.TryParse(withProse);

        Assert.IsTrue(result.Success, result.Error);
    }

    [Test]
    public void TryParse_BrokenJson_FailsWithError()
    {
        ProblemParseResult result = GeneratedProblemParser.TryParse("{ \"problemId\": ");

        Assert.IsFalse(result.Success);
        Assert.IsNotEmpty(result.Error);
    }

    [Test]
    public void TryParse_NoJsonAtAll_FailsWithError()
    {
        ProblemParseResult result = GeneratedProblemParser.TryParse("すみません、生成できませんでした。");

        Assert.IsFalse(result.Success);
    }
}
