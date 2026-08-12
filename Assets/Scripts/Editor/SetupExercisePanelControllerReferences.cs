using TMPro;
using TryAR.ExerciseManage;
using TryAR.PlantUML;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class SetupExercisePanelControllerReferences
{
    [MenuItem("Tools/TryAR/Setup ExercisePanelController References")]
    public static void Execute()
    {
        ExercisePanelController controller = Object.FindFirstObjectByType<ExercisePanelController>();
        if (controller == null)
        {
            Debug.LogError("ExercisePanelController not found in the active scene.");
            return;
        }

        GameObject problemPanel = GameObject.Find("ProblemPanel");
        GameObject hintPanel = GameObject.Find("AIHintPanel") ?? GameObject.Find("AIPanel");
        GameObject diagramPanel = GameObject.Find("ConnectionPanel");
        GameObject feedbackPanel = FindInactiveSceneObjectByName("FeedBackPanel");

        RawImage diagramImage = FindRawImage(diagramPanel?.transform, "DiagramDisplay");
        RawImage playerDiagramImage = FindRawImage(
            FindChildByNameRecursive(feedbackPanel?.transform, "PlayerConnectionPanel"),
            "DiagramDisplay");
        RawImage correctDiagramImage = FindRawImage(
            FindChildByNameRecursive(feedbackPanel?.transform, "CorrectConnectionPanel"),
            "DiagramDisplay");

        SerializedObject serializedController = new SerializedObject(controller);
        Undo.RecordObject(controller, "Setup ExercisePanelController References");

        SetObjectReference(serializedController, "_problemPanel", problemPanel);
        SetObjectReference(serializedController, "_hintFeedbackPanel", hintPanel);
        SetObjectReference(serializedController, "_diagramPanel", diagramPanel);
        SetObjectReference(serializedController, "_feedbackPanel", feedbackPanel);
        SetObjectReference(serializedController, "_diagramImage", diagramImage);
        SetObjectReference(serializedController, "_playerDiagramDisplay", playerDiagramImage);
        SetObjectReference(serializedController, "_correctDiagramDisplay", correctDiagramImage);
        SetObjectReference(serializedController, "_checkButton", FindButton("CheckButton"));
        SetObjectReference(serializedController, "_finishButton", FindButton("FinishButton"));
        SetObjectReference(serializedController, "_diagramRenderer", Object.FindFirstObjectByType<PlantUMLRenderer>());
        SetObjectReference(serializedController, "_diagramExporter", Object.FindFirstObjectByType<NetworkDiagramExporter>());
        SetObjectReference(serializedController, "_exerciseManager", Object.FindFirstObjectByType<NetworkExerciseManager>());
        SetObjectReference(serializedController, "_problemText", FindText(problemPanel?.transform, "ProblemText"));
        SetObjectReference(serializedController, "_hintDisplayText", FindText(hintPanel?.transform, "HintText", "HintDisplayText"));
        SetObjectReference(serializedController, "_feedbackDisplayText", FindText(feedbackPanel?.transform, "FeedbackText", "FeedbackDisplayText"));
        SetObjectReference(serializedController, "_requestFeedbackButton", FindButton("FinishButton"));

        SerializedProperty hintPanelName = serializedController.FindProperty("_hintFeedbackPanelName");
        if (hintPanelName != null)
        {
            hintPanelName.stringValue = hintPanel != null ? hintPanel.name : "AIHintPanel";
        }

        serializedController.ApplyModifiedProperties();
        EditorUtility.SetDirty(controller);

        ConfigureHintManager(
            Object.FindFirstObjectByType<AIHintManager>(),
            Object.FindFirstObjectByType<NetworkExerciseManager>(),
            Object.FindFirstObjectByType<NetworkDiagramExporter>(),
            hintPanel);

        ConfigureFeedbackManager(
            Object.FindFirstObjectByType<AIFeedbackManager>(),
            Object.FindFirstObjectByType<NetworkExerciseManager>(),
            Object.FindFirstObjectByType<NetworkDiagramExporter>(),
            feedbackPanel);

        ConfigureDiagramComponent(
            diagramPanel != null ? diagramPanel.GetComponentInChildren<ManualConnectionDiagram>(true) : null,
            Object.FindFirstObjectByType<NetworkExerciseManager>(),
            Object.FindFirstObjectByType<NetworkDiagramExporter>());

        foreach (ManualConnectionDiagram diagram in Object.FindObjectsByType<ManualConnectionDiagram>(FindObjectsSortMode.None))
        {
            ConfigureDiagramComponent(
                diagram,
                Object.FindFirstObjectByType<NetworkExerciseManager>(),
                Object.FindFirstObjectByType<NetworkDiagramExporter>());
        }

        foreach (AnswerKeyDiagram diagram in Object.FindObjectsByType<AnswerKeyDiagram>(FindObjectsSortMode.None))
        {
            ConfigureDiagramComponent(
                diagram,
                Object.FindFirstObjectByType<NetworkExerciseManager>(),
                Object.FindFirstObjectByType<NetworkDiagramExporter>());
        }

        foreach (RealtimeConnectionDiagram diagram in Object.FindObjectsByType<RealtimeConnectionDiagram>(FindObjectsSortMode.None))
        {
            ConfigureDiagramComponent(
                diagram,
                Object.FindFirstObjectByType<NetworkExerciseManager>(),
                Object.FindFirstObjectByType<NetworkDiagramExporter>());
        }

        if (controller.gameObject.scene.IsValid())
        {
            EditorSceneManager.MarkSceneDirty(controller.gameObject.scene);
        }

        Debug.Log("Exercise scene references have been configured for the active scene.");
    }

    private static void SetObjectReference(SerializedObject serializedObject, string propertyName, Object value)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property != null)
        {
            property.objectReferenceValue = value;
        }
    }

    private static Button FindButton(string objectName)
    {
        GameObject target = GameObject.Find(objectName) ?? FindInactiveSceneObjectByName(objectName);
        return target != null ? target.GetComponent<Button>() : null;
    }

    private static void ConfigureHintManager(
        AIHintManager manager,
        NetworkExerciseManager exerciseManager,
        NetworkDiagramExporter diagramExporter,
        GameObject hintPanel)
    {
        if (manager == null)
            return;

        SerializedObject so = new SerializedObject(manager);
        Undo.RecordObject(manager, "Setup AIHintManager References");
        SetObjectReference(so, "_exerciseManager", exerciseManager);
        SetObjectReference(so, "_diagramExporter", diagramExporter);
        SetObjectReference(so, "_requestHintButton", FindButton("AIHintButton"));
        SetObjectReference(so, "_hintDisplayText", FindText(hintPanel?.transform, "HintText", "HintDisplayText"));
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(manager);
    }

    private static void ConfigureFeedbackManager(
        AIFeedbackManager manager,
        NetworkExerciseManager exerciseManager,
        NetworkDiagramExporter diagramExporter,
        GameObject feedbackPanel)
    {
        if (manager == null)
            return;

        SerializedObject so = new SerializedObject(manager);
        Undo.RecordObject(manager, "Setup AIFeedbackManager References");
        SetObjectReference(so, "_exerciseManager", exerciseManager);
        SetObjectReference(so, "_diagramExporter", diagramExporter);
        SetObjectReference(so, "_requestFeedbackButton", FindButton("FinishButton"));
        SetObjectReference(so, "_feedbackDisplayText", FindText(feedbackPanel?.transform, "FeedbackText", "FeedbackDisplayText"));
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(manager);
    }

    private static void ConfigureDiagramComponent(
        Object component,
        NetworkExerciseManager exerciseManager,
        NetworkDiagramExporter diagramExporter)
    {
        if (component == null)
            return;

        SerializedObject so = new SerializedObject(component);
        Undo.RecordObject(component, "Setup Diagram References");
        SetObjectReference(so, "_exerciseManager", exerciseManager);
        SetObjectReference(so, "_diagramExporter", diagramExporter);
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(component);
    }

    private static TextMeshProUGUI FindText(Transform root, params string[] preferredNames)
    {
        if (root == null)
            return null;

        foreach (string preferredName in preferredNames)
        {
            Transform child = FindChildByNameRecursive(root, preferredName);
            if (child != null)
            {
                TextMeshProUGUI text = child.GetComponent<TextMeshProUGUI>();
                if (text != null)
                    return text;
            }
        }

        return root.GetComponentInChildren<TextMeshProUGUI>(true);
    }

    private static RawImage FindRawImage(Transform root, string preferredName)
    {
        if (root == null)
            return null;

        Transform child = FindChildByNameRecursive(root, preferredName);
        if (child != null)
        {
            RawImage rawImage = child.GetComponent<RawImage>();
            if (rawImage != null)
                return rawImage;
        }

        return root.GetComponentInChildren<RawImage>(true);
    }

    private static Transform FindChildByNameRecursive(Transform parent, string name)
    {
        if (parent == null)
            return null;

        foreach (Transform child in parent)
        {
            if (child.name == name)
                return child;

            Transform found = FindChildByNameRecursive(child, name);
            if (found != null)
                return found;
        }

        return null;
    }

    private static GameObject FindInactiveSceneObjectByName(string objectName)
    {
        foreach (GameObject go in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (go.scene.IsValid() && go.scene.isLoaded && go.name == objectName)
            {
                return go;
            }
        }

        return null;
    }
}
