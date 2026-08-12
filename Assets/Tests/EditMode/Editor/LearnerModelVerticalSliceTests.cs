using System;
using NUnit.Framework;
using TryAR.Learning;
using TryAR.ProblemGeneration;

/// <summary>
/// 縦切り統合テスト: セッション JSON → 理解度更新 → 弱概念抽出 → 生成条件 → IProblemGenerator 引き渡し。
/// D4（AIProblemGenerator）が実装すべきインターフェースの使われ方の実例でもある。
/// </summary>
public class LearnerModelVerticalSliceTests
{
    private const string Now = "2026-07-03 12:00:00";

    /// <summary>D4 実装までのテスト用フェイク。要求された生成条件を記録し、固定の問題を返す。</summary>
    private class FakeProblemGenerator : IProblemGenerator
    {
        public GenerationRequest LastRequest;

        public void RequestProblem(
            GenerationRequest request,
            Action<GeneratedProblemData> onSuccess,
            Action<string> onError)
        {
            LastRequest = request;
            onSuccess(new GeneratedProblemData
            {
                schemaVersion = "1.0",
                problemId = "gen_test_01",
                learnerId = request.learnerId,
                targetConcepts = request.targetConceptIds,
                difficulty = request.difficulty,
                problemText = "テスト問題",
                learningGoal = "テスト目標",
                scenario = new GeneratedScenario()
            });
        }
    }

    [Test]
    public void SessionJson_To_GenerationRequest_EndToEnd()
    {
        // 1. セッション JSON の読み込み（ファイル境界。ここではインメモリ供給源）
        var source = new LearningTestData.InMemorySessionJsonSource()
            .Add("session1.json", LearningTestData.SessionJsonInterruptedWithRouterPortErrors);
        SessionLoadResult loaded = new LearnerHistoryStore(source).LoadForLearner("P003");
        Assert.AreEqual(1, loaded.Sessions.Count, string.Join(" / ", loaded.Errors));

        // 2. 理解度更新
        var state = new KnowledgeState { learnerId = "P003", mapId = "home_network_test" };
        var estimator = new ConceptMasteryEstimator();
        foreach (SessionLogData session in loaded.Sessions)
        {
            Assert.IsTrue(estimator.Apply(session, state, Now));
        }

        // WAN/LAN 誤り2回 + 未完了 → port.router_wan と topology が弱くなっている
        Assert.AreEqual(0.35f, state.GetMastery("port.router_wan"), 0.0001f);
        Assert.AreEqual(0.35f, state.GetMastery("topology.basic_home_network"), 0.0001f);

        // 3. 弱概念抽出と生成条件の組み立て
        ConceptMapData map = LearningTestData.CreateMinimalMap();
        GenerationRequest request = new ProblemGenerationPolicy().BuildRequest(state, map);

        CollectionAssert.Contains(request.targetConceptIds, "port.router_wan");
        CollectionAssert.Contains(request.targetConceptIds, "topology.basic_home_network");
        Assert.AreEqual(2, request.difficulty);

        // 4. 生成器への引き渡し（D4 が実装するインターフェースの接続確認）
        var generator = new FakeProblemGenerator();
        GeneratedProblemData generated = null;
        generator.RequestProblem(request, problem => generated = problem, error => Assert.Fail(error));

        Assert.IsNotNull(generated);
        Assert.AreEqual("P003", generated.learnerId);
        CollectionAssert.Contains(generated.targetConcepts, "port.router_wan");
    }

    [Test]
    public void ReplayingSameSession_DoesNotDoubleCount()
    {
        var source = new LearningTestData.InMemorySessionJsonSource()
            .Add("session1.json", LearningTestData.SessionJsonInterruptedWithRouterPortErrors);
        var store = new LearnerHistoryStore(source);
        var state = new KnowledgeState { learnerId = "P003", mapId = "home_network_test" };
        var estimator = new ConceptMasteryEstimator();

        // 同じログディレクトリを2回バッチ処理しても結果が変わらない（冪等性）
        foreach (SessionLogData session in store.LoadForLearner("P003").Sessions)
        {
            estimator.Apply(session, state, Now);
        }

        float masteryAfterFirstBatch = state.GetMastery("port.router_wan");

        foreach (SessionLogData session in store.LoadForLearner("P003").Sessions)
        {
            estimator.Apply(session, state, Now);
        }

        Assert.AreEqual(masteryAfterFirstBatch, state.GetMastery("port.router_wan"), 0.0001f);
    }
}
