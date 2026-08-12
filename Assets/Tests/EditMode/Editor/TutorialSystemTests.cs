#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class TutorialSystemTests
{
    private GameObject root;

    [SetUp]
    public void SetUp()
    {
        root = new GameObject("TutorialSystemTests_Root");
    }

    [TearDown]
    public void TearDown()
    {
        if (root != null)
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    [Test]
    public void TutorialManager_PublicCallbacksAdvanceThroughRequiredSteps()
    {
        Type managerType = FindType("TryAR.Tutorial.TutorialManager");
        Component manager = root.AddComponent(managerType);
        Invoke(manager, "SetLoadExerciseSceneOnFinish", false);

        Invoke(manager, "BeginTutorial");
        Assert.That(GetCurrentStepName(manager), Is.EqualTo("HandDetection"));

        Invoke(manager, "OnHandDetected");
        Assert.That(GetCurrentStepName(manager), Is.EqualTo("PressButton"));

        Invoke(manager, "OnButtonPressed");
        Assert.That(GetCurrentStepName(manager), Is.EqualTo("GrabObject"));

        Invoke(manager, "OnObjectGrabbed");
        Assert.That(GetCurrentStepName(manager), Is.EqualTo("PlaceObject"));

        Invoke(manager, "OnObjectPlaced");
        Assert.That(GetCurrentStepName(manager), Is.EqualTo("ConnectCable"));

        Invoke(manager, "OnCableConnected");
        Assert.That(GetCurrentStepName(manager), Is.EqualTo("Finish"));
        Assert.That((bool)managerType.GetProperty("IsCompleted").GetValue(manager), Is.True);
    }

    [Test]
    public void GhostHandPlayer_ReplaysLocalFrameRelativeToReferencePoint()
    {
        Type playerType = FindType("TryAR.Tutorial.GhostHandPlayer");
        Component player = root.AddComponent(playerType);
        var reference = CreateChild("TutorialBox").transform;
        reference.position = new Vector3(1f, 2f, 3f);
        reference.rotation = Quaternion.Euler(0f, 90f, 0f);

        var wrist = CreateChild("Wrist").transform;
        var thumb = CreateChild("Thumb").transform;
        var index = CreateChild("Index").transform;

        Invoke(player, "ConfigureMarkers", wrist, thumb, index);
        Invoke(player, "RegisterReferencePoint", "TutorialBox", reference);

        string json = @"{
  ""guideId"": ""grab_object"",
  ""referencePoint"": ""TutorialBox"",
  ""fps"": 30,
  ""hand"": ""right"",
  ""coordinateType"": ""local"",
  ""frames"": [
    {
      ""time"": 0.0,
      ""wristPosition"": [0.0, 0.1, -0.2],
      ""wristRotation"": [0.0, 0.0, 0.0, 1.0],
      ""thumbTipPosition"": [0.03, 0.08, -0.18],
      ""indexTipPosition"": [0.05, 0.09, -0.17]
    }
  ]
}";

        Assert.That((bool)Invoke(player, "PlayFromJson", json, false), Is.True);
        Assert.That((bool)Invoke(player, "EvaluateAt", 0f), Is.True);

        AssertVectorApproximately(reference.TransformPoint(new Vector3(0f, 0.1f, -0.2f)), wrist.position);
        AssertVectorApproximately(reference.TransformPoint(new Vector3(0.03f, 0.08f, -0.18f)), thumb.position);
        AssertVectorApproximately(reference.TransformPoint(new Vector3(0.05f, 0.09f, -0.17f)), index.position);
    }

    [Test]
    public void HandGuideRecorder_CapturesReferenceLocalFrameAsJson()
    {
        Type recorderType = FindType("TryAR.Tutorial.HandGuideRecorder");
        Component recorder = root.AddComponent(recorderType);
        var reference = CreateChild("TutorialBox").transform;
        reference.position = new Vector3(2f, 0f, 0f);
        reference.rotation = Quaternion.Euler(0f, 90f, 0f);

        var wrist = CreateChild("Wrist").transform;
        var thumb = CreateChild("Thumb").transform;
        var index = CreateChild("Index").transform;
        wrist.position = reference.TransformPoint(new Vector3(0f, 0.1f, -0.2f));
        wrist.rotation = reference.rotation * Quaternion.Euler(0f, 30f, 0f);
        thumb.position = reference.TransformPoint(new Vector3(0.03f, 0.08f, -0.18f));
        index.position = reference.TransformPoint(new Vector3(0.05f, 0.09f, -0.17f));

        Invoke(recorder, "Configure", "grab_object", "TutorialBox", wrist, thumb, index, reference, 30, "right", "local");
        Invoke(recorder, "BeginRecording");
        Invoke(recorder, "CaptureFrame", 0f);

        string json = (string)Invoke(recorder, "BuildJson");
        Type dataType = FindType("TryAR.Tutorial.HandGuideData");
        object data = JsonUtility.FromJson(json, dataType);
        Array frames = (Array)dataType.GetField("frames").GetValue(data);
        object frame = frames.GetValue(0);
        float[] wristPosition = (float[])frame.GetType().GetField("wristPosition").GetValue(frame);

        Assert.That((string)dataType.GetField("guideId").GetValue(data), Is.EqualTo("grab_object"));
        Assert.That((string)dataType.GetField("referencePoint").GetValue(data), Is.EqualTo("TutorialBox"));
        Assert.That(frames, Has.Length.EqualTo(1));
        AssertVectorApproximately(new Vector3(0f, 0.1f, -0.2f), new Vector3(wristPosition[0], wristPosition[1], wristPosition[2]));
    }

    private GameObject CreateChild(string name)
    {
        var child = new GameObject(name);
        child.transform.SetParent(root.transform);
        return child;
    }

    private static void AssertVectorApproximately(Vector3 expected, Vector3 actual)
    {
        Assert.That(Vector3.Distance(expected, actual), Is.LessThan(0.0001f), $"Expected {expected}, got {actual}");
    }

    private static Type FindType(string fullName)
    {
        Type type = AppDomain.CurrentDomain
            .GetAssemblies()
            .SelectMany(assembly => assembly.GetTypes())
            .FirstOrDefault(candidate => candidate.FullName == fullName || candidate.Name == fullName);

        Assert.That(type, Is.Not.Null, $"Type '{fullName}' was not found.");
        return type;
    }

    private static object Invoke(object target, string methodName, params object[] args)
    {
        MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public);
        Assert.That(method, Is.Not.Null, $"Method '{methodName}' was not found on {target.GetType().FullName}.");
        return method.Invoke(target, args);
    }

    private static string GetCurrentStepName(object manager)
    {
        object value = manager.GetType().GetProperty("CurrentStep").GetValue(manager);
        return value.ToString();
    }
}
#endif
