using TryAR.ExerciseManage;
using TryAR.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class StartSceneSetup : Editor
{
    [MenuItem("Tools/Setup Start Scene Build Timestamp")]
    public static void SetupStartSceneBuildTimestamp()
    {
        var backplate = GameObject.Find("StartPanel/CanvasRoot/UIBackplate");
        if (backplate == null)
        {
            Debug.LogError("[StartSceneSetup] StartPanel/CanvasRoot/UIBackplate not found in scene.");
            return;
        }

        var buildInfo = backplate.transform.Find("BuildTimestampText");
        var buildInfoObject = buildInfo != null
            ? buildInfo.gameObject
            : new GameObject("BuildTimestampText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(BuildTimestampDisplay));

        buildInfoObject.transform.SetParent(backplate.transform, false);
        buildInfoObject.layer = backplate.layer;

        var rectTransform = buildInfoObject.GetComponent<RectTransform>();
        rectTransform.anchorMin = new Vector2(0f, 0f);
        rectTransform.anchorMax = new Vector2(1f, 0f);
        rectTransform.pivot = new Vector2(0.5f, 0f);
        rectTransform.anchoredPosition = new Vector2(0f, 24f);
        rectTransform.sizeDelta = new Vector2(-80f, 40f);
        rectTransform.localRotation = Quaternion.identity;
        rectTransform.localScale = Vector3.one;

        var text = buildInfoObject.GetComponent<TextMeshProUGUI>();
        text.text = BuildTimestampProvider.GetDisplayText("BuildInfo");
        text.fontSize = 18f;
        text.alignment = TextAlignmentOptions.Center;
        text.enableWordWrapping = false;
        text.raycastTarget = false;
        text.color = new Color(1f, 1f, 1f, 0.78f);

        var templateText = GameObject.Find("StartPanel/CanvasRoot/UIBackplate/DescriptionText")?.GetComponent<TextMeshProUGUI>();
        if (templateText != null)
        {
            text.font = templateText.font;
            text.fontSharedMaterial = templateText.fontSharedMaterial;
        }

        EditorUtility.SetDirty(buildInfoObject);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[StartSceneSetup] Build timestamp text is ready.");
    }

    [MenuItem("Tools/Setup Start Scene Buttons")]
    public static void SetupStartSceneButtons()
    {
        var controller = Object.FindFirstObjectByType<StartMenuController>();
        if (controller == null)
        {
            Debug.LogError("[StartSceneSetup] StartMenuController not found in scene.");
            return;
        }

        var buttons = Object.FindObjectsByType<Button>(FindObjectsSortMode.None);
        int setupCount = 0;

        foreach (var button in buttons)
        {
            string buttonName = button.gameObject.name;
            if (!TryGetButtonAction(buttonName, controller, out UnityAction action, out string actionName))
            {
                Debug.Log($"[StartSceneSetup] Skipping unknown button: {buttonName}");
                continue;
            }

            ReplacePersistentListeners(button.onClick, action);
            EditorUtility.SetDirty(button);
            Debug.Log($"[StartSceneSetup] {buttonName} -> {actionName}");
            setupCount++;
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"[StartSceneSetup] Setup complete. Configured {setupCount} buttons.");
    }

    private static bool TryGetButtonAction(
        string buttonName,
        StartMenuController controller,
        out UnityAction action,
        out string actionName)
    {
        action = null;
        actionName = "";

        switch (buttonName)
        {
            case "ExerciseButton":
                action = controller.OnExerciseModeClicked;
                actionName = nameof(controller.OnExerciseModeClicked);
                return true;

            case "StudyButton":
                action = controller.OnStudyModeClicked;
                actionName = nameof(controller.OnStudyModeClicked);
                return true;

            case "StartButton":
                action = controller.OnConfirmClicked;
                actionName = nameof(controller.OnConfirmClicked);
                return true;

            case "BackButton":
                action = controller.OnBackToStartClicked;
                actionName = nameof(controller.OnBackToStartClicked);
                return true;



            default:
                return false;
        }
    }

    private static void ReplacePersistentListeners(UnityEvent unityEvent, UnityAction action)
    {
        unityEvent.RemoveAllListeners();
        for (int i = unityEvent.GetPersistentEventCount() - 1; i >= 0; i--)
        {
            UnityEventTools.RemovePersistentListener(unityEvent, i);
        }

        UnityEventTools.AddPersistentListener(unityEvent, action);
    }
}
