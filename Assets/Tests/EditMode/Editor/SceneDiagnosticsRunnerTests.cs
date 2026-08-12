using NUnit.Framework;
using TryAR.SceneDiagnostics;

public class SceneDiagnosticsRunnerTests
{
    [TestCase(false, 0, false)]
    [TestCase(false, 1, false)]
    [TestCase(true, 0, false)]
    [TestCase(true, 1, true)]
    [TestCase(true, 2, false)]
    public void CanRestore_ReturnsExpectedResult(
        bool hasLoadedScene,
        int activeLoadedSceneCount,
        bool expected)
    {
        bool actual = SceneDiagnosticsSceneSetupPolicy.CanRestore(
            hasLoadedScene,
            activeLoadedSceneCount);

        Assert.AreEqual(expected, actual);
    }
}
