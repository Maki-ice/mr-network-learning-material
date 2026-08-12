using NUnit.Framework;
using TryAR.Learning;

public class LearnerHistoryStoreTests
{
    [Test]
    public void LoadAll_ParsesSessionsFromSource()
    {
        var source = new LearningTestData.InMemorySessionJsonSource()
            .Add("session1.json", LearningTestData.SessionJsonCompletedWithRepeatedError)
            .Add("session2.json", LearningTestData.SessionJsonInterruptedWithRouterPortErrors);

        SessionLoadResult result = new LearnerHistoryStore(source).LoadAll();

        Assert.AreEqual(2, result.Sessions.Count);
        Assert.AreEqual(0, result.Errors.Count);
        Assert.AreEqual("20260703_100000_P003", result.Sessions[0].sessionId);
        Assert.AreEqual("completed", result.Sessions[0].completionStatus);
        Assert.AreEqual(4, result.Sessions[0].eventRecords.Count);
    }

    [Test]
    public void LoadAll_SkipsBrokenJsonAndRecordsError()
    {
        var source = new LearningTestData.InMemorySessionJsonSource()
            .Add("broken.json", "{ not valid json !!")
            .Add("session1.json", LearningTestData.SessionJsonCompletedWithRepeatedError);

        SessionLoadResult result = new LearnerHistoryStore(source).LoadAll();

        Assert.AreEqual(1, result.Sessions.Count);
        Assert.AreEqual(1, result.Errors.Count);
        StringAssert.Contains("broken.json", result.Errors[0]);
    }

    [Test]
    public void LoadAll_SkipsSessionWithoutSessionId()
    {
        var source = new LearningTestData.InMemorySessionJsonSource()
            .Add("noid.json", @"{ ""participantId"": ""P001"" }");

        SessionLoadResult result = new LearnerHistoryStore(source).LoadAll();

        Assert.AreEqual(0, result.Sessions.Count);
        Assert.AreEqual(1, result.Errors.Count);
    }

    [Test]
    public void LoadForLearner_FiltersByParticipantId()
    {
        string otherLearnerJson = LearningTestData.SessionJsonCompletedWithRepeatedError
            .Replace("P003", "P099")
            .Replace("20260703_100000", "20260703_120000");
        var source = new LearningTestData.InMemorySessionJsonSource()
            .Add("session1.json", LearningTestData.SessionJsonCompletedWithRepeatedError)
            .Add("session2.json", otherLearnerJson);

        SessionLoadResult result = new LearnerHistoryStore(source).LoadForLearner("P003");

        Assert.AreEqual(1, result.Sessions.Count);
        Assert.AreEqual("P003", result.Sessions[0].participantId);
    }
}
