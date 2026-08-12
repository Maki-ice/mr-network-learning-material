using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;

namespace TryAR.ExerciseManage.Editor
{
    /// <summary>
    /// 既存のExercisePanelに3タブ構成（問題、ヒント/FB、接続図）を追加するエディタウィンドウ
    /// </summary>
    public class ExerciseModePanelSetup : EditorWindow
    {
        private GameObject _targetPanel;
        private TMP_FontAsset _fontAsset;

        [MenuItem("Tools/TryAR/Setup Exercise Mode 3-Tab Panel")]
        public static void ShowWindow()
        {
            GetWindow<ExerciseModePanelSetup>("Exercise Panel Setup");
        }

        private void OnGUI()
        {
            GUILayout.Label("Exercise Panel 3タブ セットアップ", EditorStyles.boldLabel);
            GUILayout.Space(10);

            _targetPanel = (GameObject)EditorGUILayout.ObjectField(
                "対象パネル (ExercisePanel)", _targetPanel, typeof(GameObject), true);

            _fontAsset = (TMP_FontAsset)EditorGUILayout.ObjectField(
                "TMPフォント", _fontAsset, typeof(TMP_FontAsset), false);

            GUILayout.Space(10);

            if (GUILayout.Button("3タブ構成を追加"))
            {
                if (_targetPanel == null)
                {
                    EditorUtility.DisplayDialog("エラー", "ExercisePanelを選択してください", "OK");
                    return;
                }

                AddThreeTabStructure(_targetPanel);
            }

            GUILayout.Space(20);
            EditorGUILayout.HelpBox(
                "使用方法:\n" +
                "1. シーンのExercisePanelを選択\n" +
                "2. 「3タブ構成を追加」をクリック\n" +
                "3. 生成されたコンテンツパネルとタブボタンをExercisePanelControllerに割り当て\n\n" +
                "構成:\n" +
                "・問題タブ: 課題説明\n" +
                "・ヒント/FBタブ: AIヒント + フィードバック\n" +
                "・接続図タブ: PlantUML図",
                MessageType.Info);
        }

        private void AddThreeTabStructure(GameObject targetPanel)
        {
            // Canvasを持つ子オブジェクトを検索（UIBackplateの構造に合わせる）
            Canvas canvas = targetPanel.GetComponentInChildren<Canvas>();
            Transform contentParent = canvas != null ? canvas.transform : targetPanel.transform;

            // 既存のコンテンツエリアを検索または作成
            Transform existingContent = contentParent.Find("ContentArea");
            if (existingContent == null)
            {
                existingContent = CreateContentArea(contentParent);
            }

            // 3つのタブパネルを作成
            GameObject problemPanel = CreateProblemPanel(existingContent);
            GameObject hintFeedbackPanel = CreateHintFeedbackPanel(existingContent);
            hintFeedbackPanel.SetActive(false);
            GameObject diagramPanel = CreateDiagramPanel(existingContent);
            diagramPanel.SetActive(false);

            // タブボタンエリアを作成
            Transform tabArea = contentParent.Find("TabButtonArea");
            if (tabArea == null)
            {
                tabArea = CreateTabButtonArea(contentParent).transform;
            }

            // ExercisePanelControllerを追加
            var controller = targetPanel.GetComponent<ExercisePanelController>();
            if (controller == null)
            {
                controller = targetPanel.AddComponent<ExercisePanelController>();
            }

            // SerializedObjectを使って参照を設定
            SerializedObject so = new SerializedObject(controller);
            
            so.FindProperty("_problemPanel").objectReferenceValue = problemPanel;
            so.FindProperty("_hintFeedbackPanel").objectReferenceValue = hintFeedbackPanel;
            so.FindProperty("_diagramPanel").objectReferenceValue = diagramPanel;
            
            // コンテンツ参照を設定
            SetPropertyIfFound(so, "_problemText", problemPanel.transform.Find("ProblemText")?.GetComponent<TextMeshProUGUI>());
            SetPropertyIfFound(so, "_hintDisplayText", hintFeedbackPanel.transform.Find("HintDisplayText")?.GetComponent<TextMeshProUGUI>());
            SetPropertyIfFound(so, "_requestHintButton", hintFeedbackPanel.transform.Find("RequestHintButton")?.GetComponent<Button>());
            SetPropertyIfFound(so, "_feedbackDisplayText", hintFeedbackPanel.transform.Find("FeedbackDisplayText")?.GetComponent<TextMeshProUGUI>());
            SetPropertyIfFound(so, "_requestFeedbackButton", hintFeedbackPanel.transform.Find("RequestFeedbackButton")?.GetComponent<Button>());
            SetPropertyIfFound(so, "_diagramImage", diagramPanel.transform.Find("DiagramImageContainer/DiagramImage")?.GetComponent<RawImage>());
            SetPropertyIfFound(so, "_refreshDiagramButton", diagramPanel.transform.Find("RefreshDiagramButton")?.GetComponent<Button>());
            
            // タブボタン参照を設定
            SetPropertyIfFound(so, "_problemTabButton", tabArea.Find("ProblemTabButton")?.GetComponent<Button>());
            SetPropertyIfFound(so, "_hintFeedbackTabButton", tabArea.Find("HintFeedbackTabButton")?.GetComponent<Button>());
            SetPropertyIfFound(so, "_diagramTabButton", tabArea.Find("DiagramTabButton")?.GetComponent<Button>());
            
            so.ApplyModifiedProperties();

            // Undo登録
            Undo.RegisterCreatedObjectUndo(problemPanel, "Add 3-Tab Structure");
            Undo.RegisterCreatedObjectUndo(hintFeedbackPanel, "Add 3-Tab Structure");
            Undo.RegisterCreatedObjectUndo(diagramPanel, "Add 3-Tab Structure");

            Selection.activeGameObject = targetPanel;
            EditorUtility.DisplayDialog("完了", "3タブ構成を追加しました。\nExercisePanelControllerの参照を確認してください。", "OK");
        }

        private void SetPropertyIfFound(SerializedObject so, string propertyName, Object value)
        {
            if (value != null)
            {
                var prop = so.FindProperty(propertyName);
                if (prop != null)
                {
                    prop.objectReferenceValue = value;
                }
            }
        }

        private Transform CreateContentArea(Transform parent)
        {
            GameObject contentArea = new GameObject("ContentArea");
            contentArea.transform.SetParent(parent, false);
            
            var rect = contentArea.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.02f, 0.18f);
            rect.anchorMax = new Vector2(0.98f, 0.98f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            
            return contentArea.transform;
        }

        private GameObject CreateProblemPanel(Transform parent)
        {
            GameObject panel = new GameObject("ProblemPanel");
            panel.transform.SetParent(parent, false);
            
            var rect = panel.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var layout = panel.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 15;
            layout.padding = new RectOffset(15, 15, 15, 15);
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            layout.childControlHeight = true;
            layout.childControlWidth = true;

            // タイトル
            CreateTextElement(panel.transform, "ProblemTitle", "📝 演習課題", 24, new Color(0.4f, 0.8f, 1f));
            CreateDivider(panel.transform);
            // 課題説明
            CreateTextElement(panel.transform, "ProblemText", 
                "光回線を使用したインターネット接続環境を構築してください。\n\n" +
                "【接続手順】\n" +
                "1. SC（光コンセント）からONUへ光ファイバーケーブルを接続\n" +
                "2. ONUからルーターへLANケーブルを接続\n" +
                "3. ルーターからPCへLANケーブルを接続", 20, Color.white);

            return panel;
        }

        private GameObject CreateHintFeedbackPanel(Transform parent)
        {
            GameObject panel = new GameObject("HintFeedbackPanel");
            panel.transform.SetParent(parent, false);
            
            var rect = panel.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var layout = panel.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 12;
            layout.padding = new RectOffset(15, 15, 15, 15);
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            layout.childControlHeight = true;
            layout.childControlWidth = true;

            // ヒントセクション
            CreateTextElement(panel.transform, "HintTitle", "💡 AIヒント", 22, new Color(0.4f, 0.8f, 1f));
            CreateTextElement(panel.transform, "HintDisplayText", "ヒントボタンを押すとAIがアドバイスします", 18, new Color(0.9f, 0.9f, 0.9f));
            CreateButton(panel.transform, "RequestHintButton", "💡 ヒントをリクエスト", new Color(0.2f, 0.5f, 0.9f));
            
            CreateDivider(panel.transform);
            
            // フィードバックセクション
            CreateTextElement(panel.transform, "FeedbackTitle", "📊 フィードバック", 22, new Color(0.4f, 1f, 0.6f));
            CreateTextElement(panel.transform, "FeedbackDisplayText", "演習完了後、ここにAIフィードバックが表示されます", 18, new Color(0.9f, 0.9f, 0.9f));
            CreateButton(panel.transform, "RequestFeedbackButton", "📊 フィードバックを取得", new Color(0.2f, 0.7f, 0.4f));

            return panel;
        }

        private GameObject CreateDiagramPanel(Transform parent)
        {
            GameObject panel = new GameObject("DiagramPanel");
            panel.transform.SetParent(parent, false);
            
            var rect = panel.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var layout = panel.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 10;
            layout.padding = new RectOffset(15, 15, 15, 15);
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            layout.childControlHeight = true;
            layout.childControlWidth = true;

            // タイトル
            CreateTextElement(panel.transform, "DiagramTitle", "🔌 接続図", 22, new Color(1f, 0.8f, 0.4f));
            
            // 図の表示エリア
            GameObject imageContainer = new GameObject("DiagramImageContainer");
            imageContainer.transform.SetParent(panel.transform, false);
            
            var containerRect = imageContainer.AddComponent<RectTransform>();
            
            var containerBg = imageContainer.AddComponent<Image>();
            containerBg.color = new Color(0.15f, 0.15f, 0.2f, 1f);
            
            var containerLe = imageContainer.AddComponent<LayoutElement>();
            containerLe.minHeight = 200;
            containerLe.flexibleHeight = 1;
            
            // RawImage for diagram
            GameObject imageObj = new GameObject("DiagramImage");
            imageObj.transform.SetParent(imageContainer.transform, false);
            
            var imageRect = imageObj.AddComponent<RectTransform>();
            imageRect.anchorMin = Vector2.zero;
            imageRect.anchorMax = Vector2.one;
            imageRect.offsetMin = new Vector2(5, 5);
            imageRect.offsetMax = new Vector2(-5, -5);
            
            var rawImage = imageObj.AddComponent<RawImage>();
            rawImage.color = Color.white;
            
            // PlantUMLRenderer を追加
            var renderer = imageObj.AddComponent<TryAR.PlantUML.PlantUMLRenderer>();
            renderer.targetDisplay = rawImage;
            renderer.targetContainer = containerRect;
            
            // 更新ボタン
            CreateButton(panel.transform, "RefreshDiagramButton", "🔄 図を更新", new Color(0.5f, 0.5f, 0.6f));

            return panel;
        }

        private GameObject CreateTabButtonArea(Transform parent)
        {
            GameObject tabArea = new GameObject("TabButtonArea");
            tabArea.transform.SetParent(parent, false);
            
            var rect = tabArea.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.02f, 0.02f);
            rect.anchorMax = new Vector2(0.98f, 0.16f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var layout = tabArea.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 10;
            layout.padding = new RectOffset(5, 5, 5, 5);
            layout.childForceExpandHeight = true;
            layout.childForceExpandWidth = true;
            layout.childControlHeight = true;
            layout.childControlWidth = true;

            // タブボタン
            CreateTabButton(tabArea.transform, "ProblemTabButton", "📝 問題", true);
            CreateTabButton(tabArea.transform, "HintFeedbackTabButton", "💡 ヒント/FB", false);
            CreateTabButton(tabArea.transform, "DiagramTabButton", "🔌 接続図", false);

            return tabArea;
        }

        private void CreateTextElement(Transform parent, string name, string text, int fontSize, Color color)
        {
            GameObject textObj = new GameObject(name);
            textObj.transform.SetParent(parent, false);
            
            var rect = textObj.AddComponent<RectTransform>();
            
            var tmp = textObj.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.TopLeft;
            tmp.enableWordWrapping = true;
            
            // フォントが指定されている場合は適用
            if (_fontAsset != null)
            {
                tmp.font = _fontAsset;
            }

            var le = textObj.AddComponent<LayoutElement>();
            le.minHeight = fontSize * 2;
            le.flexibleHeight = 1;
        }

        private void CreateDivider(Transform parent)
        {
            GameObject divider = new GameObject("Divider");
            divider.transform.SetParent(parent, false);
            
            var image = divider.AddComponent<Image>();
            image.color = new Color(1, 1, 1, 0.2f);

            var le = divider.AddComponent<LayoutElement>();
            le.minHeight = 2;
            le.preferredHeight = 2;
            le.flexibleHeight = 0;
        }

        private void CreateButton(Transform parent, string name, string label, Color bgColor)
        {
            GameObject buttonObj = new GameObject(name);
            buttonObj.transform.SetParent(parent, false);
            
            var image = buttonObj.AddComponent<Image>();
            image.color = bgColor;
            
            var button = buttonObj.AddComponent<Button>();
            button.targetGraphic = image;
            
            // カラー設定
            var colors = button.colors;
            colors.normalColor = bgColor;
            colors.highlightedColor = bgColor * 1.2f;
            colors.pressedColor = bgColor * 0.8f;
            colors.disabledColor = new Color(0.3f, 0.3f, 0.3f, 0.5f);
            button.colors = colors;

            // ラベル
            GameObject labelObj = new GameObject("Label");
            labelObj.transform.SetParent(buttonObj.transform, false);
            
            var labelRect = labelObj.AddComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            
            var labelTmp = labelObj.AddComponent<TextMeshProUGUI>();
            labelTmp.text = label;
            labelTmp.fontSize = 18;
            labelTmp.color = Color.white;
            labelTmp.alignment = TextAlignmentOptions.Center;
            
            // フォントが指定されている場合は適用
            if (_fontAsset != null)
            {
                labelTmp.font = _fontAsset;
            }

            var le = buttonObj.AddComponent<LayoutElement>();
            le.minHeight = 40;
            le.preferredHeight = 45;
        }

        private void CreateTabButton(Transform parent, string name, string label, bool isActive)
        {
            Color bgColor = isActive 
                ? new Color(0.2f, 0.4f, 0.8f, 1f) 
                : new Color(0.3f, 0.3f, 0.35f, 1f);
                
            CreateButton(parent, name, label, bgColor);
        }
    }
}
