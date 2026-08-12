using NUnit.Framework;
using TryAR.Learning;

public class ConceptMasteryEstimatorTests
{
    private const string Now = "2026-07-03 12:00:00";
    private ConceptMasteryEstimator _estimator;
    private KnowledgeState _state;

    [SetUp]
    public void SetUp()
    {
        _estimator = new ConceptMasteryEstimator();
        _state = new KnowledgeState { learnerId = "P003", mapId = "home_network_test" };
    }

    private static SessionLogData ParseSession(string json)
    {
        return LearnerHistoryStore.ParseSessionJson(json);
    }

    [Test]
    public void Apply_RepeatedError_UsesStrongerPenaltyOnSecondOccurrence()
    {
        SessionLogData session = ParseSession(LearningTestData.SessionJsonCompletedWithRepeatedError);

        bool applied = _estimator.Apply(session, _state, Now);

        Assert.IsTrue(applied);
        // 0.5 - 0.05(初回) - 0.10(繰り返し) + 0.10(速い完了の加点) = 0.45
        Assert.AreEqual(0.45f, _state.GetMastery("cable.optical_role"), 0.0001f);
        Assert.AreEqual(3, _state.GetEvidenceCount("cable.optical_role"));
    }

    [Test]
    public void Apply_FastCompletion_AwardsAllCompletionConcepts()
    {
        SessionLogData session = ParseSession(LearningTestData.SessionJsonCompletedWithRepeatedError);

        _estimator.Apply(session, _state, Now);

        // 誤りが無かった概念は完了加点のみ: 0.5 + 0.10 = 0.60
        Assert.AreEqual(0.60f, _state.GetMastery("port.router_wan"), 0.0001f);
        Assert.AreEqual(0.60f, _state.GetMastery("topology.basic_home_network"), 0.0001f);
        foreach (string conceptId in ConceptMasteryEstimator.CompletionAwardConceptIds)
        {
            Assert.GreaterOrEqual(_state.GetEvidenceCount(conceptId), 1, conceptId);
        }
    }

    [Test]
    public void Apply_CompletionWithManyHints_AwardsSmallerDelta()
    {
        SessionLogData session = ParseSession(LearningTestData.SessionJsonCompletedWithRepeatedError);
        session.hintRequestCount = 3;

        _estimator.Apply(session, _state, Now);

        // ヒント多め完了: 0.5 + 0.03 = 0.53
        Assert.AreEqual(0.53f, _state.GetMastery("port.router_wan"), 0.0001f);
    }

    [Test]
    public void Apply_SlowCompletion_AwardsSmallerDelta()
    {
        SessionLogData session = ParseSession(LearningTestData.SessionJsonCompletedWithRepeatedError);
        session.totalDurationSeconds = MasteryUpdateRules.FAST_COMPLETION_SECONDS + 1f;

        _estimator.Apply(session, _state, Now);

        Assert.AreEqual(0.53f, _state.GetMastery("port.router_wan"), 0.0001f);
    }

    [Test]
    public void Apply_InterruptedSession_PenalizesTopologyOnly()
    {
        SessionLogData session = ParseSession(LearningTestData.SessionJsonInterruptedWithRouterPortErrors);

        _estimator.Apply(session, _state, Now);

        // port.router_wan: 0.5 - 0.05 - 0.10 = 0.35
        Assert.AreEqual(0.35f, _state.GetMastery("port.router_wan"), 0.0001f);
        // topology: 0.5 - 0.15(未完了) = 0.35
        Assert.AreEqual(0.35f, _state.GetMastery("topology.basic_home_network"), 0.0001f);
        // 完了加点は入らない
        Assert.AreEqual(0.5f, _state.GetMastery("cable.optical_role"), 0.0001f);
        Assert.AreEqual(0, _state.GetEvidenceCount("cable.optical_role"));
    }

    [Test]
    public void Apply_SameSessionTwice_IsIdempotent()
    {
        SessionLogData session = ParseSession(LearningTestData.SessionJsonCompletedWithRepeatedError);

        Assert.IsTrue(_estimator.Apply(session, _state, Now));
        float masteryAfterFirst = _state.GetMastery("cable.optical_role");

        Assert.IsFalse(_estimator.Apply(session, _state, Now), "処理済みセッションはスキップすべき");
        Assert.AreEqual(masteryAfterFirst, _state.GetMastery("cable.optical_role"), 0.0001f);
    }

    [Test]
    public void Apply_SessionWithoutId_IsRejected()
    {
        SessionLogData session = ParseSession(LearningTestData.SessionJsonCompletedWithRepeatedError);
        session.sessionId = "";

        Assert.IsFalse(_estimator.Apply(session, _state, Now));
        Assert.AreEqual(0, _state.conceptMastery.Count);
    }

    [Test]
    public void Apply_NonCheckEventsWithErrorFields_AreIgnored()
    {
        SessionLogData session = ParseSession(LearningTestData.SessionJsonCompletedWithRepeatedError);
        session.eventRecords.Add(new SessionEventRecord
        {
            eventType = "HINT_REQUEST",
            errorType = "wrong_router_port",
            relatedConceptId = "port.router_wan"
        });

        _estimator.Apply(session, _state, Now);

        // HINT_REQUEST 行の誤り情報は集計対象外。port.router_wan は完了加点のみ
        Assert.AreEqual(0.60f, _state.GetMastery("port.router_wan"), 0.0001f);
    }
}
