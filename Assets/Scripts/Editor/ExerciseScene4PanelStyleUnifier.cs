using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class ExerciseScene4PanelStyleUnifier
{
    private const string ExerciseScene4Path = "Assets/Scenes/ExerciseScene4.unity";
    private static readonly Color PanelColor = new Color(0.035f, 0.046f, 0.055f, 0.94f);
    private static readonly Color SubPanelColor = new Color(0.065f, 0.082f, 0.095f, 0.96f);
    private static readonly Color DiagramPanelColor = new Color(0.025f, 0.032f, 0.038f, 0.96f);
    private static readonly Color DiagramSurfaceColor = new Color(0.91f, 0.94f, 0.95f, 1f);
    private static readonly Color AccentColor = new Color(0.26f, 0.68f, 0.78f, 1f);
    private static readonly Color PrimaryButtonColor = new Color(0.09f, 0.36f, 0.48f, 0.98f);
    private static readonly Color SecondaryButtonColor = new Color(0.12f, 0.16f, 0.19f, 0.98f);
    private static readonly Color DangerButtonColor = new Color(0.48f, 0.16f, 0.13f, 0.98f);
    private static readonly Color InputColor = new Color(0.92f, 0.96f, 0.98f, 0.96f);
    private static readonly Color MainTextColor = new Color(0.95f, 0.98f, 1f, 1f);
    private static readonly Color MutedTextColor = new Color(0.72f, 0.80f, 0.86f, 1f);
    private const float LearnerTitleFontSize = 32f;
    private const float LearnerBodyFontSize = 24f;
    private const float LearnerButtonFontSize = 24f;

    [MenuItem("Tools/TryAR/Unify ExerciseScene4 Panel Design")]
    public static void Apply()
    {
        ApplyPanelColor("ProblemPanel", PanelColor);
        ApplyPanelColor("AIHintPanel", PanelColor);
        ApplyPanelColor("ConnectionPanel", PanelColor);

        ApplyPanelColor("AIFeedBackPanel", PanelColor);
        ApplyPanelColor("PlayerConnectionPanel", DiagramPanelColor);
        ApplyPanelColor("CorrectConnectionPanel", DiagramPanelColor);

        ApplyLearnerLayout();
        ApplyLearnerCopy();
        AssignFeedbackStatusReference();
        ApplyTextColors();
        AssignMissingTmpMaterials();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Debug.Log("[ExerciseScene4PanelStyleUnifier] Applied unified panel design to ExerciseScene4.");
    }

    [MenuItem("Tools/TryAR/Polish ExerciseScene4 Feedback Panel")]
    public static void ApplyFeedbackPanelOnly()
    {
        ApplyFeedbackPanelDesign();
        ApplyFeedbackCopy();
        AssignFeedbackStatusReference();
        ApplyTextColors();
        AssignMissingTmpMaterials();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Debug.Log("[ExerciseScene4PanelStyleUnifier] Polished ExerciseScene4 feedback panel.");
    }

    public static void ApplyFeedbackPanelOnlyBatch()
    {
        if (EditorSceneManager.GetActiveScene().path != ExerciseScene4Path)
        {
            EditorSceneManager.OpenScene(ExerciseScene4Path, OpenSceneMode.Single);
        }

        ApplyFeedbackPanelOnly();
    }

    private static void ApplyPanelColor(string name, Color color)
    {
        GameObject panel = FindSceneObject(name);
        if (panel == null)
        {
            Debug.LogWarning($"[ExerciseScene4PanelStyleUnifier] Panel not found: {name}");
            return;
        }

        Image image = panel.GetComponent<Image>();
        if (image == null)
        {
            image = Undo.AddComponent<Image>(panel);
        }

        Undo.RecordObject(image, "Unify ExerciseScene4 Panel Design");
        image.color = color;
        image.raycastTarget = true;
        EditorUtility.SetDirty(image);

        ApplyNestedPanelTone(panel.transform);
    }

    private static void ApplyLearnerLayout()
    {
        ConfigureRootCanvas("ExerciseCanvasRoot", new Vector2(1960f, 700f), Vector3.one * 0.00072f, 36f);
        ConfigureRootCanvas("FeedbackCanvasRoot", new Vector2(1960f, 660f), Vector3.one * 0.00072f, 36f);

        ConfigureLearnerPanel("ProblemPanel", 620f, 640f, "ProblemText", true);
        ConfigureLearnerPanel("AIHintPanel", 560f, 640f, "Title", true);
        ConfigureLearnerPanel("ConnectionPanel", 620f, 640f, "Title", true);

        ConfigureLearnerPanel("AIFeedBackPanel", 620f, 580f, "Title", true);
        ConfigureLearnerPanel("PlayerConnectionPanel", 560f, 580f, "Title", false);
        ConfigureLearnerPanel("CorrectConnectionPanel", 560f, 580f, "Title", false);

        ConfigureButtonRect("FinishButton", new Vector2(0f, -282f), new Vector2(390f, 68f));
        ConfigureButtonRect("AIHintButton", new Vector2(0f, -282f), new Vector2(340f, 68f));
        ConfigureButtonRect("CheckButton", new Vector2(0f, -282f), new Vector2(340f, 68f));
        ConfigureButtonRect("EndButton", new Vector2(0f, -252f), new Vector2(340f, 68f));
    }

    private static void ApplyFeedbackPanelDesign()
    {
        ApplyPanelColor("AIFeedBackPanel", PanelColor);
        ApplyPanelColor("PlayerConnectionPanel", DiagramPanelColor);
        ApplyPanelColor("CorrectConnectionPanel", DiagramPanelColor);

        ConfigureRootCanvas("FeedbackCanvasRoot", new Vector2(2060f, 700f), Vector3.one * 0.00072f, 34f);

        ConfigureLearnerPanel("AIFeedBackPanel", 620f, 640f, "Title", true);
        ConfigureLearnerPanel("PlayerConnectionPanel", 620f, 640f, "Title", false);
        ConfigureLearnerPanel("CorrectConnectionPanel", 620f, 640f, "Title", false);

        ConfigureButtonRect("EndButton", new Vector2(0f, -278f), new Vector2(360f, 70f));
        ApplyButtonColor("EndButton", SecondaryButtonColor);
        ConfigureFeedbackTextSurface();
        ConfigureDiagramSurface("PlayerConnectionPanel");
        ConfigureDiagramSurface("CorrectConnectionPanel");
    }

    private static void ConfigureFeedbackTextSurface()
    {
        GameObject panel = FindSceneObject("AIFeedBackPanel");
        Transform content = panel != null ? FindDescendant(panel.transform, "Content") : null;
        if (content != null)
        {
            ConfigureRect(content.gameObject, new Vector2(0f, -4f), new Vector2(510f, 330f));
        }

        Transform contents = panel != null ? FindDescendant(panel.transform, "Contents") : null;
        if (contents != null)
        {
            ConfigureRect(contents.gameObject, new Vector2(0f, 126f), new Vector2(510f, 58f));
            ConfigureText(contents.GetComponent<TextMeshProUGUI>(), 18f, FontStyles.Bold, TextAlignmentOptions.Center);
        }

        Transform feedbackText = panel != null ? FindDescendant(panel.transform, "FeedbackText") : null;
        if (feedbackText != null)
        {
            ConfigureText(feedbackText.GetComponent<TextMeshProUGUI>(), 22f, FontStyles.Normal, TextAlignmentOptions.TopLeft);
        }
    }

    private static void ConfigureDiagramSurface(string panelName)
    {
        GameObject panel = FindSceneObject(panelName);
        Transform diagramDisplay = panel != null ? FindDescendant(panel.transform, "DiagramDisplay") : null;
        if (diagramDisplay == null)
        {
            return;
        }

        ConfigureRect(diagramDisplay.gameObject, new Vector2(0f, -30f), new Vector2(510f, 430f));

        RawImage rawImage = diagramDisplay.GetComponent<RawImage>();
        if (rawImage != null)
        {
            Undo.RecordObject(rawImage, "Polish ExerciseScene4 Feedback Panel");
            rawImage.color = DiagramSurfaceColor;
            rawImage.raycastTarget = false;
            EditorUtility.SetDirty(rawImage);
        }
    }

    private static void ConfigureRootCanvas(string name, Vector2 size, Vector3 scale, float spacing)
    {
        GameObject root = FindSceneObject(name);
        if (root == null)
        {
            return;
        }

        RectTransform rect = root.GetComponent<RectTransform>();
        if (rect != null)
        {
            Undo.RecordObject(rect, "Unify ExerciseScene4 Panel Design");
            rect.sizeDelta = size;
            rect.localScale = scale;
            EditorUtility.SetDirty(rect);
        }

        HorizontalLayoutGroup layout = root.GetComponent<HorizontalLayoutGroup>();
        if (layout != null)
        {
            Undo.RecordObject(layout, "Unify ExerciseScene4 Panel Design");
            layout.spacing = spacing;
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            EditorUtility.SetDirty(layout);
        }
    }

    private static void ConfigureLearnerPanel(string panelName, float width, float height, string titleObjectName, bool hasActionButton)
    {
        GameObject panel = FindSceneObject(panelName);
        if (panel == null)
        {
            return;
        }

        RectTransform rect = panel.GetComponent<RectTransform>();
        if (rect != null)
        {
            Undo.RecordObject(rect, "Unify ExerciseScene4 Panel Design");
            rect.sizeDelta = new Vector2(width, height);
            EditorUtility.SetDirty(rect);
        }

        LayoutElement layout = panel.GetComponent<LayoutElement>();
        if (layout == null)
        {
            layout = Undo.AddComponent<LayoutElement>(panel);
        }

        Undo.RecordObject(layout, "Unify ExerciseScene4 Panel Design");
        layout.preferredWidth = width;
        layout.preferredHeight = height;
        layout.minWidth = width;
        layout.minHeight = height;
        EditorUtility.SetDirty(layout);

        Transform title = FindDescendant(panel.transform, titleObjectName);
        if (title != null)
        {
            ConfigureText(title.GetComponent<TextMeshProUGUI>(), LearnerTitleFontSize, FontStyles.Bold, TextAlignmentOptions.Center);
            ConfigureRect(title.gameObject, new Vector2(0f, height * 0.43f), new Vector2(width - 80f, 64f));
        }

        Transform line = FindDescendant(panel.transform, "HorizontalLine");
        if (line != null)
        {
            ConfigureRect(line.gameObject, new Vector2(0f, height * 0.35f), new Vector2(width - 90f, 5f));
            Image lineImage = line.GetComponent<Image>();
            if (lineImage != null)
            {
                Undo.RecordObject(lineImage, "Unify ExerciseScene4 Panel Design");
                lineImage.color = AccentColor;
                EditorUtility.SetDirty(lineImage);
            }
        }

        Transform content = FindContentContainer(panel.transform);
        if (content != null)
        {
            float contentHeight = hasActionButton ? height - 260f : height - 190f;
            float contentCenterY = hasActionButton ? -24f : -18f;
            ConfigureRect(content.gameObject, new Vector2(0f, contentCenterY), new Vector2(width - 80f, contentHeight));

            foreach (TextMeshProUGUI text in content.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                ConfigureText(text, LearnerBodyFontSize, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            }
        }

        Transform diagramDisplay = FindDescendant(panel.transform, "DiagramDisplay");
        if (diagramDisplay != null)
        {
            float diagramHeight = hasActionButton ? height - 260f : height - 190f;
            ConfigureRect(diagramDisplay.gameObject, new Vector2(0f, hasActionButton ? -24f : -18f), new Vector2(width - 80f, diagramHeight));
        }
    }

    private static bool IsInsideButton(Transform transform)
    {
        Transform current = transform;
        while (current != null)
        {
            if (current.GetComponent<Button>() != null)
            {
                return true;
            }

            current = current.parent;
        }

        return false;
    }

    private static Transform FindContentContainer(Transform panel)
    {
        Transform contents = FindDescendant(panel, "Contents");
        if (contents != null && !IsInsideButton(contents))
        {
            return contents;
        }

        Transform content = FindDescendant(panel, "Content");
        if (content != null && !IsInsideButton(content))
        {
            return content;
        }

        return null;
    }

    private static void ApplyLearnerCopy()
    {
        SetTextUnderPanel("ProblemPanel", "ProblemText", "1  課題");
        SetFirstBodyTextUnderPanel(
            "ProblemPanel",
            "光回線を使ってインターネットにつながる配線を完成させます。\n\n1. 光コンセントから ONU へ光ファイバーを接続\n2. ONU からルーターへ LAN ケーブルを接続\n3. ルーターから PC へ LAN ケーブルを接続\n\n接続したら右の「判定する」を押してください。");

        SetTextUnderPanel("AIHintPanel", "Title", "2  ヒント");
        SetTextUnderPanel("AIHintPanel", "HintText", "迷ったらヒントを押してください。\n答えをそのまま見る前に、次に確認する場所だけを表示します。");

        SetTextUnderPanel("ConnectionPanel", "Title", "3  接続図");
        SetTextUnderPanel("AIFeedBackPanel", "Title", "フィードバック");
        SetTextUnderPanel("AIFeedBackPanel", "FeedbackText", "判定後、ここに良かった点と直す点が表示されます。");
        SetTextUnderPanel("PlayerConnectionPanel", "Title", "あなたの接続");
        SetTextUnderPanel("CorrectConnectionPanel", "Title", "正しい接続");

        SetButtonLabel("FinishButton", "完了・フィードバック");
        SetButtonLabel("AIHintButton", "ヒントを見る");
        SetButtonLabel("CheckButton", "判定する");
        SetButtonLabel("EndButton", "スタートに戻る");
        SetButtonLabel("StartExerciseButton", "演習へ進む");
        SetButtonLabel("SkipTutorialButton", "スキップ");
    }

    private static void ApplyFeedbackCopy()
    {
        SetTextUnderPanel("AIFeedBackPanel", "Title", "フィードバック");
        SetTextUnderPanel("AIFeedBackPanel", "Contents", "判定結果");
        SetTextUnderPanel("AIFeedBackPanel", "FeedbackText", "判定後、ここに良かった点と直す点が表示されます。");
        SetTextUnderPanel("PlayerConnectionPanel", "Title", "あなたの接続");
        SetTextUnderPanel("CorrectConnectionPanel", "Title", "正しい接続");
        SetButtonLabel("EndButton", "スタートに戻る");
    }



    private static void AssignFeedbackStatusReference()
    {
        TryAR.ExerciseManage.ExerciseFeedbackFlowController controller =
            Object.FindFirstObjectByType<TryAR.ExerciseManage.ExerciseFeedbackFlowController>(FindObjectsInactive.Include);
        GameObject feedbackTextObject = FindSceneObject("FeedbackText");
        TextMeshProUGUI feedbackText = feedbackTextObject != null
            ? feedbackTextObject.GetComponent<TextMeshProUGUI>()
            : null;

        if (controller == null || feedbackText == null)
        {
            return;
        }

        SerializedObject serializedObject = new SerializedObject(controller);
        SerializedProperty property = serializedObject.FindProperty("_feedbackStatusText");
        if (property != null)
        {
            property.objectReferenceValue = feedbackText;
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(controller);
        }
    }

    private static void ApplyNestedPanelTone(Transform root)
    {
        foreach (Image image in root.GetComponentsInChildren<Image>(true))
        {
            if (image == null || image.gameObject == root.gameObject)
            {
                continue;
            }

            string objectName = image.gameObject.name;
            if (objectName.Contains("Background") || objectName.Contains("Viewport") || objectName.Contains("Content"))
            {
                Undo.RecordObject(image, "Unify ExerciseScene4 Panel Design");
                image.color = SubPanelColor;
                EditorUtility.SetDirty(image);
            }
        }
    }



    private static void ApplyButtonColor(string name, Color color)
    {
        GameObject buttonObject = FindSceneObject(name);
        if (buttonObject == null)
        {
            return;
        }

        Image image = buttonObject.GetComponent<Image>();
        if (image == null)
        {
            image = Undo.AddComponent<Image>(buttonObject);
        }

        Undo.RecordObject(image, "Unify ExerciseScene4 Panel Design");
        image.color = color;
        image.raycastTarget = true;
        EditorUtility.SetDirty(image);

        TextMeshProUGUI[] labels = buttonObject.GetComponentsInChildren<TextMeshProUGUI>(true);
        foreach (TextMeshProUGUI label in labels)
        {
            Undo.RecordObject(label, "Unify ExerciseScene4 Panel Design");
            label.color = MainTextColor;
            label.alignment = TextAlignmentOptions.Center;
            EditorUtility.SetDirty(label);
        }
    }

    private static void ApplyTextColors()
    {
        string[] panelRoots =
        {
            "ExercisePanel",
            "FeedBackPanel"
        };

        foreach (string rootName in panelRoots)
        {
            GameObject root = FindSceneObject(rootName);
            if (root == null)
            {
                continue;
            }

            foreach (TextMeshProUGUI text in root.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (text == null)
                {
                    continue;
                }

                Undo.RecordObject(text, "Unify ExerciseScene4 Panel Design");
                string objectName = text.gameObject.name;
                bool isMuted = objectName.Contains("Placeholder") || objectName.Contains("LogPath") || objectName.Contains("ConnectionStatus");
                text.color = isMuted ? MutedTextColor : MainTextColor;
                text.raycastTarget = false;
                if (objectName.Contains("Title") || objectName.Contains("ProblemText") || objectName.Contains("StepIndicator"))
                {
                    text.fontSize = Mathf.Max(text.fontSize, 26f);
                    text.fontStyle = FontStyles.Bold;
                }
                EditorUtility.SetDirty(text);
            }
        }
    }

    private static void ConfigureButtonRect(string name, Vector2 anchoredPosition, Vector2 sizeDelta)
    {
        GameObject button = FindSceneObject(name);
        if (button != null)
        {
            ConfigureRect(button, anchoredPosition, sizeDelta);
        }
    }

    private static void ConfigureRectIfFound(string name, Vector2 anchoredPosition, Vector2 sizeDelta)
    {
        GameObject obj = FindSceneObject(name);
        if (obj != null)
        {
            ConfigureRect(obj, anchoredPosition, sizeDelta);
        }
    }

    private static void ConfigureRect(GameObject obj, Vector2 anchoredPosition, Vector2 sizeDelta)
    {
        RectTransform rect = obj.GetComponent<RectTransform>();
        if (rect == null)
        {
            return;
        }

        Undo.RecordObject(rect, "Unify ExerciseScene4 Panel Design");
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = sizeDelta;
        EditorUtility.SetDirty(rect);
    }

    private static void SetTextUnderPanel(string panelName, string textObjectName, string value)
    {
        GameObject panel = FindSceneObject(panelName);
        Transform textTransform = panel != null ? FindDescendant(panel.transform, textObjectName) : null;
        TextMeshProUGUI text = textTransform != null ? textTransform.GetComponent<TextMeshProUGUI>() : null;
        if (text == null)
        {
            return;
        }

        Undo.RecordObject(text, "Unify ExerciseScene4 Panel Design");
        text.text = value;
        text.color = MainTextColor;
        text.raycastTarget = false;
        EditorUtility.SetDirty(text);
    }

    private static void SetFirstBodyTextUnderPanel(string panelName, string value)
    {
        GameObject panel = FindSceneObject(panelName);
        if (panel == null)
        {
            return;
        }

        foreach (TextMeshProUGUI text in panel.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            if (text == null || text.gameObject.name == "ProblemText" || IsInsideButton(text.transform))
            {
                continue;
            }

            Undo.RecordObject(text, "Unify ExerciseScene4 Panel Design");
            text.text = value;
            text.fontSize = LearnerBodyFontSize;
            text.fontStyle = FontStyles.Normal;
            text.alignment = TextAlignmentOptions.TopLeft;
            text.color = MainTextColor;
            text.raycastTarget = false;
            EditorUtility.SetDirty(text);
            return;
        }
    }

    private static void SetButtonLabel(string buttonName, string label)
    {
        GameObject button = FindSceneObject(buttonName);
        TextMeshProUGUI text = button != null ? button.GetComponentInChildren<TextMeshProUGUI>(true) : null;
        if (text == null)
        {
            return;
        }

        Undo.RecordObject(text, "Unify ExerciseScene4 Panel Design");
        text.text = label;
        text.fontSize = LearnerButtonFontSize;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.color = MainTextColor;
        text.raycastTarget = false;
        EditorUtility.SetDirty(text);
    }

    private static void ConfigureText(TextMeshProUGUI text, float fontSize, FontStyles style, TextAlignmentOptions alignment)
    {
        if (text == null)
        {
            return;
        }

        Undo.RecordObject(text, "Unify ExerciseScene4 Panel Design");
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.alignment = alignment;
        text.color = MainTextColor;
        text.raycastTarget = false;
        EditorUtility.SetDirty(text);
    }

    private static Transform FindDescendant(Transform root, string name)
    {
        if (root == null)
        {
            return null;
        }

        foreach (Transform child in root)
        {
            if (child.name == name)
            {
                return child;
            }

            Transform result = FindDescendant(child, name);
            if (result != null)
            {
                return result;
            }
        }

        return null;
    }

    private static void AssignMissingTmpMaterials()
    {
        foreach (TextMeshProUGUI text in Resources.FindObjectsOfTypeAll<TextMeshProUGUI>())
        {
            if (text == null || !text.gameObject.scene.IsValid())
            {
                continue;
            }

            if (text.font == null)
            {
                Undo.RecordObject(text, "Assign TMP Font");
                text.font = TMP_Settings.defaultFontAsset;
            }

            if (text.font != null && text.fontSharedMaterial == null)
            {
                Undo.RecordObject(text, "Assign TMP Material");
                text.fontSharedMaterial = text.font.material;
            }
        }
    }

    private static GameObject FindSceneObject(string name)
    {
        foreach (GameObject candidate in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (candidate.name == name && candidate.scene.IsValid())
            {
                return candidate;
            }
        }

        return null;
    }
}
