using TryAR.ExerciseManage;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ExerciseUIComponentSetup
{
    private const string DefaultThemePath = "Assets/UISet/Themes/UIThemeCustomBrandExample1.asset";

    [MenuItem("Tools/TryAR/Setup Exercise UI Components")]
    public static void Setup()
    {
        GameObject exercisePanel = FindSceneObject("ExercisePanel");
        GameObject feedbackPanel = FindSceneObject("FeedBackPanel");

        UIPanelVisibilityController exerciseVisibility = EnsurePanelVisibility(exercisePanel, true);
        UIPanelVisibilityController feedbackVisibility = EnsurePanelVisibility(feedbackPanel, false);
        EnsureTheme(exercisePanel);
        EnsureTheme(feedbackPanel);

        if (exercisePanel != null)
        {
            ExerciseFeedbackFlowController flowController =
                EnsureComponent<ExerciseFeedbackFlowController>(exercisePanel);

            SerializedObject flow = new SerializedObject(flowController);
            SetReference(flow, "_exercisePanel", exerciseVisibility);
            SetReference(flow, "_feedbackPanel", feedbackVisibility);
            flow.ApplyModifiedPropertiesWithoutUndo();

            ExercisePanelController panelController = exercisePanel.GetComponent<ExercisePanelController>();
            if (panelController != null)
            {
                SerializedObject panel = new SerializedObject(panelController);
                SetReference(panel, "_feedbackFlowController", flowController);
                panel.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(panelController);
            }

            EditorUtility.SetDirty(flowController);
        }

        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("[ExerciseUIComponentSetup] Exercise UI component setup completed.");
    }

    private static UIPanelVisibilityController EnsurePanelVisibility(GameObject target, bool visibleOnStart)
    {
        if (target == null)
        {
            return null;
        }

        CanvasGroup canvasGroup = EnsureComponent<CanvasGroup>(target);
        UIPanelVisibilityController visibility = EnsureComponent<UIPanelVisibilityController>(target);

        SerializedObject serialized = new SerializedObject(visibility);
        SetReference(serialized, "_canvasGroup", canvasGroup);
        SetBool(serialized, "_visibleOnStart", visibleOnStart);
        serialized.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(canvasGroup);
        EditorUtility.SetDirty(visibility);
        return visibility;
    }

    private static void EnsureTheme(GameObject target)
    {
        if (target == null)
        {
            return;
        }

        Component themeManager = target.GetComponent("UIThemeManager");
        if (themeManager == null)
        {
            return;
        }

        Object themeAsset = AssetDatabase.LoadAssetAtPath<Object>(DefaultThemePath);
        if (themeAsset == null)
        {
            Debug.LogWarning($"[ExerciseUIComponentSetup] Theme asset was not found: {DefaultThemePath}");
            return;
        }

        SerializedObject serialized = new SerializedObject(themeManager);
        SerializedProperty themes = serialized.FindProperty("_themes");
        if (themes != null && themes.isArray && themes.arraySize == 0)
        {
            themes.arraySize = 1;
            themes.GetArrayElementAtIndex(0).objectReferenceValue = themeAsset;
        }

        SerializedProperty themeIndex = serialized.FindProperty("_currentThemeIndex");
        if (themeIndex != null)
        {
            themeIndex.intValue = 0;
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(themeManager);
    }

    private static T EnsureComponent<T>(GameObject target) where T : Component
    {
        T component = target.GetComponent<T>();
        if (component == null)
        {
            component = Undo.AddComponent<T>(target);
        }

        return component;
    }

    private static GameObject FindSceneObject(string objectName)
    {
        foreach (GameObject candidate in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (candidate.scene.isLoaded && candidate.name == objectName)
            {
                return candidate;
            }
        }

        Debug.LogWarning($"[ExerciseUIComponentSetup] Scene object '{objectName}' was not found.");
        return null;
    }

    private static void SetReference(SerializedObject serialized, string propertyName, Object value)
    {
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property != null)
        {
            property.objectReferenceValue = value;
        }
    }

    private static void SetBool(SerializedObject serialized, string propertyName, bool value)
    {
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property != null)
        {
            property.boolValue = value;
        }
    }
}
