using System.IO;
using NUnit.Framework;
using TryAR.Learning;

public class KnowledgeStateStoreTests
{
    private const string Now = "2026-07-03 12:00:00";
    private string _tempDirectory;
    private KnowledgeStateStore _store;

    [SetUp]
    public void SetUp()
    {
        _tempDirectory = Path.Combine(Path.GetTempPath(), "KnowledgeStateStoreTests_" + Path.GetRandomFileName());
        _store = new KnowledgeStateStore(_tempDirectory);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, true);
        }
    }

    [Test]
    public void Load_MissingFile_ReturnsFreshState()
    {
        KnowledgeStateLoadResult result = _store.Load("P001", "home_network_test", Now);

        Assert.IsTrue(result.IsFreshState);
        Assert.AreEqual("P001", result.State.learnerId);
        Assert.AreEqual("home_network_test", result.State.mapId);
        Assert.AreEqual(Now, result.State.createdAt);
        Assert.AreEqual(0, result.State.conceptMastery.Count);
    }

    [Test]
    public void SaveAndLoad_RoundTripsMasteryAndProcessedSessions()
    {
        KnowledgeState state = _store.Load("P002", "home_network_test", Now).State;
        state.ApplyDelta("cable.optical_role", -0.05f, Now);
        state.ApplyDelta("port.router_wan", 0.10f, Now);
        state.MarkProcessed("session_001");
        _store.Save(state);

        KnowledgeStateLoadResult reloaded = _store.Load("P002", "home_network_test", Now);

        Assert.IsFalse(reloaded.IsFreshState);
        Assert.AreEqual(0.45f, reloaded.State.GetMastery("cable.optical_role"), 0.0001f);
        Assert.AreEqual(0.60f, reloaded.State.GetMastery("port.router_wan"), 0.0001f);
        Assert.AreEqual(1, reloaded.State.GetEvidenceCount("cable.optical_role"));
        Assert.IsTrue(reloaded.State.HasProcessed("session_001"));
    }

    [Test]
    public void Load_CorruptJson_QuarantinesFileAndStartsFresh()
    {
        Directory.CreateDirectory(_tempDirectory);
        string path = _store.GetFilePath("P003");
        File.WriteAllText(path, "{ this is not valid json");

        KnowledgeStateLoadResult result = _store.Load("P003", "home_network_test", Now);

        Assert.IsTrue(result.IsFreshState);
        Assert.IsFalse(File.Exists(path), "破損ファイルは退避されるべき");
        Assert.IsTrue(File.Exists(path + ".corrupt"), "破損ファイルは .corrupt に残るべき");
        Assert.IsTrue(result.Warnings.Count > 0);
    }

    [Test]
    public void Load_OutOfRangeMastery_IsClampedWithWarning()
    {
        Directory.CreateDirectory(_tempDirectory);
        File.WriteAllText(
            _store.GetFilePath("P004"),
            @"{ ""schemaVersion"": ""1.0"", ""learnerId"": ""P004"", ""mapId"": ""m"",
                ""createdAt"": ""x"", ""updatedAt"": ""x"", ""processedSessionIds"": [],
                ""conceptMastery"": { ""cable.optical_role"": { ""mastery"": 1.7, ""evidenceCount"": 1, ""lastUpdatedAt"": ""x"" } } }");

        KnowledgeStateLoadResult result = _store.Load("P004", "m", Now);

        Assert.IsFalse(result.IsFreshState);
        Assert.AreEqual(1.0f, result.State.GetMastery("cable.optical_role"), 0.0001f);
        Assert.IsTrue(result.Warnings.Count > 0);
    }

    [Test]
    public void ApplyDelta_ClampsAtLowerBound()
    {
        KnowledgeState state = _store.Load("P005", "m", Now).State;
        for (int i = 0; i < 20; i++)
        {
            state.ApplyDelta("cable.optical_role", -0.10f, Now);
        }

        Assert.AreEqual(0f, state.GetMastery("cable.optical_role"), 0.0001f);
        Assert.AreEqual(20, state.GetEvidenceCount("cable.optical_role"));
    }
}
