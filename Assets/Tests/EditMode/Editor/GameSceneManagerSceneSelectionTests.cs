#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class GameSceneManagerSceneSelectionTests
{
    private GameObject createdObject;

    [TearDown]
    public void TearDown()
    {
        if (createdObject != null)
        {
            UnityEngine.Object.DestroyImmediate(createdObject);
        }

        Type managerType = FindType("TryAR.ExerciseManage.GameSceneManager");
        FieldInfo instanceField = managerType.GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
        instanceField?.SetValue(null, null);
    }

    [Test]
    public void DefaultExerciseSceneIsExerciseScene4()
    {
        Type managerType = FindType("TryAR.ExerciseManage.GameSceneManager");
        createdObject = new GameObject("GameSceneManagerSceneSelectionTests_Manager");
        Component manager = createdObject.AddComponent(managerType);

        string sceneName = (string)managerType.GetProperty("ExerciseSceneName").GetValue(manager);

        Assert.That(sceneName, Is.EqualTo("ExerciseScene4"));
    }

    [Test]
    public void MarkerSetDefaultsToSetAAndCanSelectSetB()
    {
        Type managerType = FindType("TryAR.ExerciseManage.GameSceneManager");
        Type markerSetType = FindType("TryAR.ExerciseManage.MarkerSet");
        createdObject = new GameObject("GameSceneManagerSceneSelectionTests_MarkerSetManager");
        Component manager = createdObject.AddComponent(managerType);

        PropertyInfo selectedMarkerSet = managerType.GetProperty("SelectedMarkerSet");
        MethodInfo selectMarkerSet = managerType.GetMethod("SelectMarkerSet");
        object setA = Enum.Parse(markerSetType, "SetA");
        object setB = Enum.Parse(markerSetType, "SetB");

        Assert.That(selectedMarkerSet, Is.Not.Null);
        Assert.That(selectMarkerSet, Is.Not.Null);
        Assert.That(selectedMarkerSet.GetValue(manager), Is.EqualTo(setA));

        selectMarkerSet.Invoke(manager, new[] { setB });

        Assert.That(selectedMarkerSet.GetValue(manager), Is.EqualTo(setB));
    }

    [TestCase("SetA", 0, true)]
    [TestCase("SetA", 3, true)]
    [TestCase("SetA", 10, false)]
    [TestCase("SetB", 3, false)]
    [TestCase("SetB", 10, true)]
    [TestCase("SetB", 13, true)]
    public void MarkerSetAcceptsOnlyItsFourMarkerIds(string setName, int markerId, bool expected)
    {
        Type managerType = FindType("TryAR.ExerciseManage.GameSceneManager");
        Type markerSetType = FindType("TryAR.ExerciseManage.MarkerSet");
        MethodInfo isMarkerIdInSet = managerType.GetMethod("IsMarkerIdInSet", BindingFlags.Static | BindingFlags.Public);
        object markerSet = Enum.Parse(markerSetType, setName);

        Assert.That(isMarkerIdInSet, Is.Not.Null);
        Assert.That(isMarkerIdInSet.Invoke(null, new[] { (object)markerId, markerSet }), Is.EqualTo(expected));
    }

    [Test]
    public void StartPanelExposesSeparateMarkerSetHandlers()
    {
        string source = File.ReadAllText("Assets/Scripts/ExerciseManage/StartMenuController.cs");
        string setABody = ExtractMethodBody(source, "public void OnSetAExerciseClicked()");
        string setBBody = ExtractMethodBody(source, "public void OnSetBExerciseClicked()");

        StringAssert.Contains("StartExerciseWithMarkerSet(MarkerSet.SetA);", setABody);
        StringAssert.Contains("StartExerciseWithMarkerSet(MarkerSet.SetB);", setBBody);
    }

    [Test]
    public void StartSceneSerializesExerciseScene4()
    {
        string sceneText = File.ReadAllText("Assets/Scenes/StartSceneEX.unity");

        StringAssert.Contains("_exerciseSceneType: 2", sceneText);
    }

    [Test]
    public void StartSceneSkipsTutorialBeforeExercise()
    {
        string sceneText = File.ReadAllText("Assets/Scenes/StartSceneEX.unity");

        StringAssert.Contains("_launchTutorialBeforeExercise: 0", sceneText);
    }

    [Test]
    public void ExerciseModeButtonUsesDirectConfirmPath()
    {
        string source = File.ReadAllText("Assets/Scripts/ExerciseManage/StartMenuController.cs");
        string methodBody = ExtractMethodBody(source, "public void OnExerciseModeClicked()");

        StringAssert.Contains("OnConfirmClicked();", methodBody);
        StringAssert.DoesNotContain("ShowScenarioPanel();", methodBody);
    }

    [Test]
    public void TutorialSceneIsNotRequiredInBuildSettings()
    {
        string buildSettingsText = File.ReadAllText("ProjectSettings/EditorBuildSettings.asset").Replace("\r\n", "\n");

        StringAssert.DoesNotContain("Assets/Scenes/TutorialScene.unity", buildSettingsText);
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

    private static string ExtractMethodBody(string source, string signature)
    {
        int signatureIndex = source.IndexOf(signature, StringComparison.Ordinal);
        Assert.That(signatureIndex, Is.GreaterThanOrEqualTo(0), $"Method '{signature}' was not found.");

        int openingBrace = source.IndexOf('{', signatureIndex);
        Assert.That(openingBrace, Is.GreaterThanOrEqualTo(0), $"Opening brace for '{signature}' was not found.");

        int depth = 0;
        for (int index = openingBrace; index < source.Length; index++)
        {
            if (source[index] == '{') depth++;
            if (source[index] == '}') depth--;

            if (depth == 0)
            {
                return source.Substring(openingBrace, index - openingBrace + 1);
            }
        }

        Assert.Fail($"Closing brace for '{signature}' was not found.");
        return string.Empty;
    }
}
#endif
