using System.Collections.Generic;
using TryAR.ExerciseManage;
using TryAR.PlantUML;
using UnityEditor;
using UnityEngine;

public static class ValidateExerciseSceneReferences
{
    [MenuItem("Tools/TryAR/Validate Exercise Scene References")]
    public static void Execute()
    {
        var issues = new List<string>();

        ValidateExercisePanelController(issues);
        ValidateHintManager(issues);
        ValidateFeedbackManager(issues);
        ValidateDiagramComponents(issues);

        if (issues.Count == 0)
        {
            Debug.Log("ExerciseScene3 reference validation passed.");
            return;
        }

        Debug.LogWarning("ExerciseScene3 reference validation found issues:\n- " + string.Join("\n- ", issues));
    }

    private static void ValidateExercisePanelController(List<string> issues)
    {
        ExercisePanelController controller = Object.FindFirstObjectByType<ExercisePanelController>();
        if (controller == null)
        {
            issues.Add("ExercisePanelController is missing from the scene.");
            return;
        }

        SerializedObject so = new SerializedObject(controller);
        RequireObject(so, "_problemPanel", issues);
        RequireObject(so, "_hintFeedbackPanel", issues);
        RequireObject(so, "_diagramPanel", issues);
        RequireObject(so, "_feedbackPanel", issues);
        RequireObject(so, "_diagramImage", issues);
        RequireObject(so, "_playerDiagramDisplay", issues);
        RequireObject(so, "_correctDiagramDisplay", issues);
        RequireObject(so, "_checkButton", issues);
        RequireObject(so, "_finishButton", issues);
        RequireObject(so, "_diagramRenderer", issues);
        RequireObject(so, "_diagramExporter", issues);
        RequireObject(so, "_exerciseManager", issues);
    }

    private static void ValidateHintManager(List<string> issues)
    {
        AIHintManager manager = Object.FindFirstObjectByType<AIHintManager>();
        if (manager == null)
        {
            issues.Add("AIHintManager is missing from the scene.");
            return;
        }

        SerializedObject so = new SerializedObject(manager);
        RequireObject(so, "_exerciseManager", issues);
        RequireObject(so, "_diagramExporter", issues);
        RequireObject(so, "_hintDisplayText", issues);
        RequireObject(so, "_requestHintButton", issues);
    }

    private static void ValidateFeedbackManager(List<string> issues)
    {
        AIFeedbackManager manager = Object.FindFirstObjectByType<AIFeedbackManager>();
        if (manager == null)
        {
            issues.Add("AIFeedbackManager is missing from the scene.");
            return;
        }

        SerializedObject so = new SerializedObject(manager);
        RequireObject(so, "_exerciseManager", issues);
        RequireObject(so, "_diagramExporter", issues);
        RequireObject(so, "_feedbackDisplayText", issues);
        RequireObject(so, "_requestFeedbackButton", issues);
    }

    private static void ValidateDiagramComponents(List<string> issues)
    {
        foreach (ManualConnectionDiagram diagram in Object.FindObjectsByType<ManualConnectionDiagram>(FindObjectsSortMode.None))
        {
            SerializedObject so = new SerializedObject(diagram);
            RequireObject(so, "_exerciseManager", issues, diagram.name);
            RequireObject(so, "_diagramExporter", issues, diagram.name);
        }

        foreach (AnswerKeyDiagram diagram in Object.FindObjectsByType<AnswerKeyDiagram>(FindObjectsSortMode.None))
        {
            SerializedObject so = new SerializedObject(diagram);
            RequireObject(so, "_exerciseManager", issues, diagram.name);
            RequireObject(so, "_diagramExporter", issues, diagram.name);
        }

        foreach (RealtimeConnectionDiagram diagram in Object.FindObjectsByType<RealtimeConnectionDiagram>(FindObjectsSortMode.None))
        {
            SerializedObject so = new SerializedObject(diagram);
            RequireObject(so, "_exerciseManager", issues, diagram.name);
            RequireObject(so, "_diagramExporter", issues, diagram.name);
        }
    }

    private static void RequireObject(SerializedObject so, string propertyName, List<string> issues, string ownerName = null)
    {
        SerializedProperty property = so.FindProperty(propertyName);
        if (property == null)
        {
            issues.Add($"{so.targetObject.GetType().Name}: property '{propertyName}' was not found.");
            return;
        }

        if (property.objectReferenceValue == null)
        {
            string ownerLabel = string.IsNullOrEmpty(ownerName) ? so.targetObject.name : ownerName;
            issues.Add($"{ownerLabel}: '{propertyName}' is not assigned.");
        }
    }
}
