using System.Reflection;
using NUnit.Framework;

public class ExerciseFeedbackFlowControllerTests
{
    [Test]
    public void FeedbackFlowControllerDefinesUnityUiFeedbackDiagramPath()
    {
        System.Type controllerType = FindType("TryAR.ExerciseManage.ExerciseFeedbackFlowController");
        Assert.NotNull(controllerType);

        Assert.NotNull(controllerType.GetField("_playerDiagramDisplay", BindingFlags.Instance | BindingFlags.NonPublic));
        Assert.NotNull(controllerType.GetField("_correctDiagramDisplay", BindingFlags.Instance | BindingFlags.NonPublic));
        Assert.NotNull(controllerType.GetField("_diagramExporter", BindingFlags.Instance | BindingFlags.NonPublic));
        Assert.NotNull(controllerType.GetField("_exerciseManager", BindingFlags.Instance | BindingFlags.NonPublic));
        Assert.NotNull(controllerType.GetMethod("TryRenderFeedbackDiagramWithUnityUI", BindingFlags.Instance | BindingFlags.NonPublic));
    }

    private static System.Type FindType(string fullName)
    {
        foreach (System.Reflection.Assembly assembly in System.AppDomain.CurrentDomain.GetAssemblies())
        {
            System.Type type = assembly.GetType(fullName);
            if (type != null)
            {
                return type;
            }
        }

        return null;
    }
}
