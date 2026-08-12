using NUnit.Framework;
using TryAR.Learning;
using TryAR.ProblemGeneration;

public class ProblemGenerationPolicyTests
{
    private const string Now = "2026-07-03 12:00:00";
    private ProblemGenerationPolicy _policy;
    private ConceptMapData _map;
    private KnowledgeState _state;

    [SetUp]
    public void SetUp()
    {
        _policy = new ProblemGenerationPolicy();
        _map = LearningTestData.CreateMinimalMap();
        _state = new KnowledgeState { learnerId = "P003", mapId = _map.mapId };
    }

    private void SetMastery(string conceptId, float mastery, int evidenceCount)
    {
        ConceptMastery entry = _state.GetOrCreate(conceptId, Now);
        entry.mastery = mastery;
        entry.evidenceCount = evidenceCount;
    }

    [Test]
    public void BuildRequest_SelectsWeakObservableConceptsInAscendingMasteryOrder()
    {
        SetMastery("port.router_wan", 0.35f, 3);
        SetMastery("cable.optical_role", 0.45f, 2);
        SetMastery("connection.sc_onu", 0.80f, 4);
        SetMastery("topology.basic_home_network", 0.60f, 4);

        GenerationRequest request = _policy.BuildRequest(_state, _map);

        Assert.AreEqual(new[] { "port.router_wan", "cable.optical_role" }, request.targetConceptIds);
        Assert.AreEqual("P003", request.learnerId);
        Assert.AreEqual(_map.mapId, request.mapId);
    }

    [Test]
    public void BuildRequest_LimitsTargetsToMaxCount()
    {
        SetMastery("port.router_wan", 0.10f, 1);
        SetMastery("cable.optical_role", 0.20f, 1);
        SetMastery("connection.sc_onu", 0.30f, 1);
        SetMastery("topology.basic_home_network", 0.40f, 1);

        GenerationRequest request = _policy.BuildRequest(
            _state, _map, new ProblemGenerationPolicySettings { MaxTargetConcepts = 2 });

        Assert.AreEqual(2, request.targetConceptIds.Count);
        Assert.AreEqual("port.router_wan", request.targetConceptIds[0]);
    }

    [Test]
    public void BuildRequest_NoObservedWeakness_FallsBackToLowestMastery()
    {
        // 観測実績なし（evidenceCount 0、全概念が初期値 0.5）でも探索的に出題する
        GenerationRequest request = _policy.BuildRequest(_state, _map);

        Assert.AreEqual(3, request.targetConceptIds.Count);
    }

    [Test]
    public void BuildRequest_MaintainsMasteredPrerequisites()
    {
        // connection.sc_onu が弱く、その前提 cable.optical_role は十分理解している
        SetMastery("connection.sc_onu", 0.30f, 2);
        SetMastery("cable.optical_role", 0.80f, 4);
        SetMastery("port.router_wan", 0.70f, 3);
        SetMastery("topology.basic_home_network", 0.70f, 3);

        GenerationRequest request = _policy.BuildRequest(_state, _map);

        Assert.AreEqual(new[] { "connection.sc_onu" }, request.targetConceptIds);
        CollectionAssert.Contains(request.maintainConceptIds, "cable.optical_role");
        CollectionAssert.DoesNotContain(request.maintainConceptIds, "connection.sc_onu");
    }

    [Test]
    public void BuildRequest_WeakPrerequisiteIsNotMaintained()
    {
        SetMastery("connection.sc_onu", 0.30f, 2);
        SetMastery("cable.optical_role", 0.30f, 2);
        SetMastery("port.router_wan", 0.70f, 3);
        SetMastery("topology.basic_home_network", 0.70f, 3);

        GenerationRequest request = _policy.BuildRequest(_state, _map);

        // 前提も弱いなら重点概念側に入り、維持概念には入らない
        CollectionAssert.Contains(request.targetConceptIds, "cable.optical_role");
        CollectionAssert.DoesNotContain(request.maintainConceptIds, "cable.optical_role");
    }

    [Test]
    public void BuildRequest_DifficultyReflectsWeakestMastery()
    {
        SetMastery("port.router_wan", 0.10f, 2);

        GenerationRequest lowMastery = _policy.BuildRequest(_state, _map);
        Assert.AreEqual(1, lowMastery.difficulty);

        SetMastery("port.router_wan", 0.40f, 2);
        GenerationRequest midMastery = _policy.BuildRequest(_state, _map);
        Assert.AreEqual(2, midMastery.difficulty);
    }

    [Test]
    public void BuildRequest_IgnoresNonObservableConcepts()
    {
        _map.concepts.Add(LearningTestData.CreateConcept("device.sc_role", "device", false));
        SetMastery("device.sc_role", 0.10f, 5);

        GenerationRequest request = _policy.BuildRequest(_state, _map);

        CollectionAssert.DoesNotContain(request.targetConceptIds, "device.sc_role");
    }
}
