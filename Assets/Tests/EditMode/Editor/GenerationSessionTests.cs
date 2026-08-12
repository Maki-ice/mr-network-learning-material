using NUnit.Framework;
using TryAR.ProblemGeneration;

/// <summary>
/// 生成試行ループ（パース→検証→リトライプロンプト更新）のテスト。
/// AIProblemGenerator の通信部を除いた中核ロジックはここで検証される。
/// </summary>
public class GenerationSessionTests
{
    private static GenerationSession CreateSession(int maxRetryCount = 2)
    {
        var request = new GenerationRequest
        {
            learnerId = "P003",
            targetConceptIds = new System.Collections.Generic.List<string> { "port.router_wan" },
            difficulty = 2,
            connectionCount = 3
        };
        // 概念マップ null = 概念存在チェックのみスキップ（他の検証は全て有効）
        return new GenerationSession(request, maxRetryCount, new GeneratedProblemValidator());
    }

    [Test]
    public void HandleResponse_ValidJson_SucceedsOnFirstAttempt()
    {
        GenerationSession session = CreateSession();

        GenerationOutcome outcome = session.HandleResponse(GenerationPromptAndParserTests.ValidResponseJson);

        Assert.IsTrue(outcome.Success, string.Join(" / ", outcome.Errors));
        Assert.AreEqual("gen_20260705_120000_P003_01", outcome.Problem.problemId);
        Assert.AreEqual(0, session.AttemptErrorLog.Count);
    }

    [Test]
    public void HandleResponse_BrokenThenValid_RecoversViaRetryPrompt()
    {
        GenerationSession session = CreateSession();
        string initialPrompt = session.CurrentUserPrompt;

        GenerationOutcome first = session.HandleResponse("{ broken json");
        Assert.IsFalse(first.Success);
        Assert.IsTrue(session.CanRetry);
        Assert.AreNotEqual(initialPrompt, session.CurrentUserPrompt);
        StringAssert.Contains("検証に不合格", session.CurrentUserPrompt);

        GenerationOutcome second = session.HandleResponse(GenerationPromptAndParserTests.ValidResponseJson);
        Assert.IsTrue(second.Success);
    }

    [Test]
    public void HandleResponse_SchemaViolation_ReportsSpecificErrorInRetryPrompt()
    {
        GenerationSession session = CreateSession();
        string invalid = GenerationPromptAndParserTests.ValidResponseJson.Replace("\"Router\"", "\"Switch\"");

        GenerationOutcome outcome = session.HandleResponse(invalid);

        Assert.IsFalse(outcome.Success);
        StringAssert.Contains("Switch", session.CurrentUserPrompt);
    }

    [Test]
    public void CanRetry_ExhaustedAfterMaxRetries()
    {
        GenerationSession session = CreateSession(maxRetryCount: 2);

        for (int i = 0; i < 3; i++)
        {
            Assert.IsTrue(session.CanRetry, $"試行 {i + 1} 回目までは可能");
            session.HandleResponse("{ broken json");
        }

        Assert.IsFalse(session.CanRetry, "3回失敗（初回+リトライ2回）で打ち切り");
        Assert.AreEqual(3, session.AttemptErrorLog.Count);
    }
}
