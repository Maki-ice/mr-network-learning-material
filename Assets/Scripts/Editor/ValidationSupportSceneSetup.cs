using TMPro;
using TryAR.ExerciseManage;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class ValidationSupportSceneSetup
{
    private const string MenuPath = "Tools/TryAR/Setup High School Validation Support UI";
    private static readonly Color PanelColor = new Color(0.035f, 0.046f, 0.055f, 0.94f);
    private static readonly Color PrimaryButtonColor = new Color(0.09f, 0.36f, 0.48f, 0.98f);

    public static void SetupForScene4()
    {
        string scenePath = "Assets/Scenes/ExerciseScene4.unity";
        EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        Setup();
    }

    [MenuItem(MenuPath)]
    public static void Setup()
    {
        // 実験者パネルは ExercisePanelController へ統合済みのため、ここではチュートリアルUIのみを構築する。
        GameObject root = FindOrCreateRoot("_ValidationSupport");
        GameObject canvasObject = FindOrCreateChild(root.transform, "ValidationSupportCanvas");
        Canvas canvas = EnsureComponent<Canvas>(canvasObject);
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 100;

        RectTransform canvasRect = EnsureRectTransform(canvasObject);
        canvasRect.sizeDelta = new Vector2(900f, 760f);
        canvasRect.localPosition = new Vector3(0.45f, 1.45f, 1.2f);
        canvasRect.localEulerAngles = new Vector3(0f, -25f, 0f);
        canvasRect.localScale = Vector3.one * 0.0012f;

        EnsureComponent<CanvasScaler>(canvasObject).dynamicPixelsPerUnit = 12f;
        EnsureComponent<GraphicRaycaster>(canvasObject);

        // 旧実験者パネルが残っていれば除去する（過去にセットアップ済みのシーン対策）。
        RemoveLegacyExperimenterPanel(canvasObject);

        GameObject tutorialPanel = FindOrCreateChild(canvasObject.transform, "TutorialPanel");
        RectTransform tutorialRect = ConfigureRect(tutorialPanel, new Vector2(0f, -20f), new Vector2(760f, 300f));
        tutorialRect.anchorMin = new Vector2(0.5f, 0.5f);
        tutorialRect.anchorMax = new Vector2(0.5f, 0.5f);
        Image tutorialImage = EnsureComponent<Image>(tutorialPanel);
        tutorialImage.color = PanelColor;
        tutorialPanel.SetActive(false);

        TextMeshProUGUI stepText = CreateText(tutorialPanel.transform, "StepIndicatorText", "チュートリアル", 22, TextAlignmentOptions.Center);
        ConfigureRect(stepText.gameObject, new Vector2(0f, 112f), new Vector2(680f, 36f));
        TextMeshProUGUI instructionText = CreateText(tutorialPanel.transform, "InstructionText", "", 22, TextAlignmentOptions.Center);
        ConfigureRect(instructionText.gameObject, new Vector2(0f, 20f), new Vector2(680f, 132f));
        Button skipButton = CreateButton(tutorialPanel.transform, "SkipTutorialButton", "スキップ");
        ConfigureRect(skipButton.gameObject, new Vector2(-120f, -112f), new Vector2(180f, 44f));
        Button startExerciseButton = CreateButton(tutorialPanel.transform, "StartExerciseButton", "本番へ");
        ConfigureRect(startExerciseButton.gameObject, new Vector2(120f, -112f), new Vector2(180f, 44f));

        TutorialModeController tutorial = EnsureComponent<TutorialModeController>(canvasObject);
        SerializedObject tutorialSo = new SerializedObject(tutorial);
        SetObject(tutorialSo, "_instructionText", instructionText);
        SetObject(tutorialSo, "_stepIndicatorText", stepText);
        SetObject(tutorialSo, "_skipTutorialButton", skipButton);
        SetObject(tutorialSo, "_startExerciseButton", startExerciseButton);
        SetObject(tutorialSo, "_tutorialPanel", tutorialPanel);
        tutorialSo.ApplyModifiedPropertiesWithoutUndo();

        ReplacePersistentListener(skipButton, tutorial.SkipTutorial);
        ReplacePersistentListener(startExerciseButton, tutorial.StartMainExercise);

        EnsureEventSystem();

        EditorUtility.SetDirty(root);
        EditorSceneManager.MarkSceneDirty(root.scene);
        EditorSceneManager.SaveScene(root.scene);
        Debug.Log("[ValidationSupportSceneSetup] Tutorial support UI is ready (experimenter panel is integrated into ExercisePanelController).");
    }

    private static void RemoveLegacyExperimenterPanel(GameObject canvasObject)
    {
        Transform legacy = canvasObject.transform.Find("ExperimenterSupportPanel");
        if (legacy != null)
        {
            Undo.DestroyObjectImmediate(legacy.gameObject);
        }

        // 旧 ExperimenterPanelController（スクリプト削除で Missing になっている場合を含む）を除去。
        GameObjectUtility.RemoveMonoBehavioursWithMissingScript(canvasObject);
    }

    private static GameObject FindOrCreateRoot(string name)
    {
        GameObject existing = FindSceneObject(name);
        if (existing != null)
        {
            return existing;
        }

        GameObject created = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(created, "Create Validation Support Root");
        return created;
    }

    private static GameObject FindOrCreateChild(Transform parent, string name)
    {
        Transform child = parent.Find(name);
        if (child != null)
        {
            return child.gameObject;
        }

        GameObject created = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(created, "Create Validation Support Object");
        created.transform.SetParent(parent, false);
        return created;
    }

    private static TextMeshProUGUI CreateText(Transform parent, string name, string text, int fontSize, TextAlignmentOptions alignment)
    {
        GameObject obj = FindOrCreateChild(parent, name);
        TextMeshProUGUI tmp = EnsureComponent<TextMeshProUGUI>(obj);
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = Color.white;
        tmp.alignment = alignment;
        tmp.raycastTarget = false;
        AssignDefaultFont(tmp);
        return tmp;
    }

    private static void AssignDefaultFont(TextMeshProUGUI tmp)
    {
        if (tmp.font == null)
        {
            tmp.font = TMP_Settings.defaultFontAsset;
        }

        if (tmp.font != null && tmp.fontSharedMaterial == null)
        {
            tmp.fontSharedMaterial = tmp.font.material;
        }
    }

    private static Button CreateButton(Transform parent, string name, string label)
    {
        GameObject obj = FindOrCreateChild(parent, name);
        Image image = EnsureComponent<Image>(obj);
        image.color = PrimaryButtonColor;
        Button button = EnsureComponent<Button>(obj);

        TextMeshProUGUI text = CreateText(obj.transform, "Label", label, 18, TextAlignmentOptions.Center);
        ConfigureRect(text.gameObject, Vector2.zero, new Vector2(130f, 34f));
        return button;
    }

    private static RectTransform ConfigureRect(GameObject obj, Vector2 anchoredPosition, Vector2 sizeDelta)
    {
        RectTransform rect = EnsureRectTransform(obj);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = sizeDelta;
        return rect;
    }

    private static RectTransform EnsureRectTransform(GameObject obj)
    {
        RectTransform rect = obj.GetComponent<RectTransform>();
        if (rect == null)
        {
            rect = Undo.AddComponent<RectTransform>(obj);
        }

        return rect;
    }

    private static T EnsureComponent<T>(GameObject obj) where T : Component
    {
        T component = obj.GetComponent<T>();
        if (component == null)
        {
            component = Undo.AddComponent<T>(obj);
        }

        return component;
    }

    private static void SetObject(SerializedObject so, string propertyName, Object value)
    {
        SerializedProperty property = so.FindProperty(propertyName);
        if (property != null)
        {
            property.objectReferenceValue = value;
        }
    }

    private static GameObject FindSceneObject(string name)
    {
        foreach (GameObject obj in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (obj.name == name && obj.scene.IsValid())
            {
                return obj;
            }
        }

        return null;
    }

    private static void ReplacePersistentListener(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null)
        {
            return;
        }

        for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
        {
            UnityEventTools.RemovePersistentListener(button.onClick, i);
        }

        button.onClick.RemoveAllListeners();
        UnityEventTools.AddPersistentListener(button.onClick, action);
        EditorUtility.SetDirty(button);
    }

    private static void EnsureEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null)
        {
            return;
        }

        GameObject eventSystem = new GameObject("EventSystem");
        Undo.RegisterCreatedObjectUndo(eventSystem, "Create EventSystem");
        eventSystem.AddComponent<EventSystem>();
        eventSystem.AddComponent<StandaloneInputModule>();
    }
}
