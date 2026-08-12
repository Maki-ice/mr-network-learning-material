using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;

namespace TryAR.MarkerTracking.Editor
{
    /// <summary>
    /// Assets/UIsetのプレハブを使用してTrackingDebugUIを自動セットアップするエディタウィンドウ
    /// </summary>
    public class TrackingDebugUISetup : EditorWindow
    {
        #region Prefab Paths
        private const string BACKPLATE_PREFAB = "Assets/UIset/Prefabs/Backplate/EmptyUIBackplateWithCanvas.prefab";
        private const string SLIDER_PREFAB = "Assets/UIset/Prefabs/Slider/MediumSlider.prefab";
        private const string BUTTON_PREFAB = "Assets/UIset/Prefabs/Button/UnityUIButtonBased/SecondaryButton_IconAndLabel_UnityUIButton.prefab";
        private const string TMP_FONT_RESOURCE = "Fonts/NotoSansJP-Medium SDF";
        #endregion

        #region Slider Range Settings
        private float _positionMin = -0.3f;
        private float _positionMax = 0.3f;
        private float _rotationMin = -180f;
        private float _rotationMax = 180f;
        private float _scaleMin = 0.1f;
        private float _scaleMax = 3.0f;
        private float _thresholdMin = 0.05f;
        private float _thresholdMax = 1.0f;
        #endregion

        private Transform _parentTransform;

        [MenuItem("Tools/TryAR/Setup Tracking Debug UI")]
        public static void ShowWindow()
        {
            GetWindow<TrackingDebugUISetup>("Tracking Debug UI Setup");
        }

        private void OnGUI()
        {
            GUILayout.Label("Tracking Debug UI セットアップ", EditorStyles.boldLabel);
            GUILayout.Space(10);

            _parentTransform = (Transform)EditorGUILayout.ObjectField(
                "親オブジェクト", _parentTransform, typeof(Transform), true);

            GUILayout.Space(10);
            GUILayout.Label("スライダー範囲設定", EditorStyles.boldLabel);
            
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("位置オフセット (m)", GUILayout.Width(120));
            _positionMin = EditorGUILayout.FloatField(_positionMin, GUILayout.Width(60));
            GUILayout.Label("~", GUILayout.Width(15));
            _positionMax = EditorGUILayout.FloatField(_positionMax, GUILayout.Width(60));
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("回転オフセット (deg)", GUILayout.Width(120));
            _rotationMin = EditorGUILayout.FloatField(_rotationMin, GUILayout.Width(60));
            GUILayout.Label("~", GUILayout.Width(15));
            _rotationMax = EditorGUILayout.FloatField(_rotationMax, GUILayout.Width(60));
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("スケール", GUILayout.Width(120));
            _scaleMin = EditorGUILayout.FloatField(_scaleMin, GUILayout.Width(60));
            GUILayout.Label("~", GUILayout.Width(15));
            _scaleMax = EditorGUILayout.FloatField(_scaleMax, GUILayout.Width(60));
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("閾値 (m)", GUILayout.Width(120));
            _thresholdMin = EditorGUILayout.FloatField(_thresholdMin, GUILayout.Width(60));
            GUILayout.Label("~", GUILayout.Width(15));
            _thresholdMax = EditorGUILayout.FloatField(_thresholdMax, GUILayout.Width(60));
            EditorGUILayout.EndHorizontal();

            GUILayout.Space(20);

            if (GUILayout.Button("UIを生成", GUILayout.Height(40)))
            {
                if (_parentTransform == null)
                {
                    // 選択中のオブジェクトを使用
                    if (Selection.activeTransform != null)
                    {
                        _parentTransform = Selection.activeTransform;
                    }
                    else
                    {
                        EditorUtility.DisplayDialog("エラー", "親オブジェクトを選択してください", "OK");
                        return;
                    }
                }

                CreateTrackingDebugUI();
            }

            GUILayout.Space(20);
            EditorGUILayout.HelpBox(
                "使用方法:\n" +
                "1. シーン内のGameObject（または空のGameObject）を親として指定\n" +
                "2. スライダー範囲を設定\n" +
                "3. 「UIを生成」をクリック\n\n" +
                "生成されるコンポーネント:\n" +
                "・マーカー選択ドロップダウン\n" +
                "・位置オフセット X/Y/Z スライダー\n" +
                "・前/次/幅 ボタン\n" +
                "・位置微調整 X/Y/Z +/- ボタン\n" +
                "・回転オフセット RX/RY/RZ スライダー\n" +
                "・回転微調整 RX/RY/RZ +/- ボタン\n" +
                "・スケール スライダー\n" +
                "・閾値 スライダー\n" +
                "・保存/選択リセット/全リセット ボタン",
                MessageType.Info);
        }

        private void CreateTrackingDebugUI()
        {
            // Load prefabs
            GameObject backplatePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BACKPLATE_PREFAB);
            GameObject sliderPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SLIDER_PREFAB);
            GameObject buttonPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BUTTON_PREFAB);

            if (backplatePrefab == null)
            {
                EditorUtility.DisplayDialog("エラー", $"Backplateプレハブが見つかりません:\n{BACKPLATE_PREFAB}", "OK");
                return;
            }

            // Create backplate panel
            GameObject panel = (GameObject)PrefabUtility.InstantiatePrefab(backplatePrefab, _parentTransform);
            panel.name = "TrackingDebugPanel";
            
            // Find canvas inside backplate
            Canvas canvas = panel.GetComponentInChildren<Canvas>();
            Transform contentParent = canvas != null ? canvas.transform : panel.transform;

            // Create layout container
            GameObject container = new GameObject("Container");
            container.transform.SetParent(contentParent, false);
            
            var containerRect = container.AddComponent<RectTransform>();
            containerRect.anchorMin = new Vector2(0.05f, 0.05f);
            containerRect.anchorMax = new Vector2(0.95f, 0.95f);
            containerRect.offsetMin = Vector2.zero;
            containerRect.offsetMax = Vector2.zero;

            var layout = container.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8;
            layout.padding = new RectOffset(10, 10, 10, 10);
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            layout.childControlHeight = true;
            layout.childControlWidth = true;

            // Title
            CreateLabel(container.transform, "TitleLabel", "トラッキング調整", 24, TextAlignmentOptions.Center);

            // Marker Dropdown - 標準TMP_Dropdownを使用
            TMP_Dropdown objectDropdown = CreateStandardDropdown(container.transform, "MarkerDropdown");
            CreateLabel(container.transform, "AdjustmentStepLabel", "調整幅: 0.005m / 1.0度", 16, TextAlignmentOptions.Center);

            // Section: Position Offset
            CreateLabel(container.transform, "PositionLabel", "位置オフセット", 18, TextAlignmentOptions.Left);

            // Position X Slider
            var (posXSlider, posXLabel) = CreateSliderWithLabel(container.transform, sliderPrefab, "PosXSlider", "X", _positionMin, _positionMax);
            
            // Position Y Slider
            var (posYSlider, posYLabel) = CreateSliderWithLabel(container.transform, sliderPrefab, "PosYSlider", "Y", _positionMin, _positionMax);
            
            // Position Z Slider
            var (posZSlider, posZLabel) = CreateSliderWithLabel(container.transform, sliderPrefab, "PosZSlider", "Z", _positionMin, _positionMax);
            TMP_Text stepLabel = FindChildText(container.transform, "AdjustmentStepLabel");

            Button previousMarkerButton = null;
            Button nextMarkerButton = null;
            Button cycleStepButton = null;
            Button posXMinusButton = null;
            Button posXPlusButton = null;
            Button posYMinusButton = null;
            Button posYPlusButton = null;
            Button posZMinusButton = null;
            Button posZPlusButton = null;
            Button rotXMinusButton = null;
            Button rotXPlusButton = null;
            Button rotYMinusButton = null;
            Button rotYPlusButton = null;
            Button rotZMinusButton = null;
            Button rotZPlusButton = null;
            Button globalRotXMinusButton = null;
            Button globalRotXPlusButton = null;
            Button globalRotYMinusButton = null;
            Button globalRotYPlusButton = null;
            Button globalRotZMinusButton = null;
            Button globalRotZPlusButton = null;
            Button resetSelectedButton = null;
            Button resetAllButton = null;

            if (buttonPrefab != null)
            {
                Button[] markerButtons = CreateButtonRow(
                    container.transform,
                    buttonPrefab,
                    ("PreviousMarkerButton", "前"),
                    ("NextMarkerButton", "次"),
                    ("CycleStepButton", "幅"));
                previousMarkerButton = markerButtons[0];
                nextMarkerButton = markerButtons[1];
                cycleStepButton = markerButtons[2];

                Button[] posXButtons = CreateButtonRow(
                    container.transform,
                    buttonPrefab,
                    ("PosXMinusButton", "X-"),
                    ("PosXPlusButton", "X+"));
                posXMinusButton = posXButtons[0];
                posXPlusButton = posXButtons[1];

                Button[] posYButtons = CreateButtonRow(
                    container.transform,
                    buttonPrefab,
                    ("PosYMinusButton", "Y-"),
                    ("PosYPlusButton", "Y+"));
                posYMinusButton = posYButtons[0];
                posYPlusButton = posYButtons[1];

                Button[] posZButtons = CreateButtonRow(
                    container.transform,
                    buttonPrefab,
                    ("PosZMinusButton", "Z-"),
                    ("PosZPlusButton", "Z+"));
                posZMinusButton = posZButtons[0];
                posZPlusButton = posZButtons[1];
            }

            // Section: Rotation Offset
            CreateLabel(container.transform, "RotationLabel", "回転オフセット", 18, TextAlignmentOptions.Left);
            var (rotXSlider, rotXLabel) = CreateSliderWithLabel(container.transform, sliderPrefab, "RotXSlider", "RX", _rotationMin, _rotationMax, "deg");
            var (rotYSlider, rotYLabel) = CreateSliderWithLabel(container.transform, sliderPrefab, "RotYSlider", "RY", _rotationMin, _rotationMax, "deg");
            var (rotZSlider, rotZLabel) = CreateSliderWithLabel(container.transform, sliderPrefab, "RotZSlider", "RZ", _rotationMin, _rotationMax, "deg");

            // Section: Scale
            CreateLabel(container.transform, "ScaleLabel", "スケール", 18, TextAlignmentOptions.Left);
            var (scaleSlider, scaleLabel) = CreateSliderWithLabel(container.transform, sliderPrefab, "ScaleSlider", "Scale", _scaleMin, _scaleMax);

            // Section: Threshold
            CreateLabel(container.transform, "ThresholdLabel", "距離閾値", 18, TextAlignmentOptions.Left);
            var (thresholdSlider, thresholdLabel) = CreateSliderWithLabel(container.transform, sliderPrefab, "ThresholdSlider", "Threshold", _thresholdMin, _thresholdMax);
            CreateLabel(container.transform, "RotationOffsetLabel", "Rot X:0.0 Y:0.0 Z:0.0 deg", 16, TextAlignmentOptions.Center);
            TMP_Text rotationLabel = FindChildText(container.transform, "RotationOffsetLabel");

            if (buttonPrefab != null)
            {
                Button[] rotationButtons = CreateButtonRow(
                    container.transform,
                    buttonPrefab,
                    ("RotXMinusButton", "RX-"),
                    ("RotXPlusButton", "RX+"),
                    ("RotYMinusButton", "RY-"),
                    ("RotYPlusButton", "RY+"),
                    ("RotZMinusButton", "RZ-"),
                    ("RotZPlusButton", "RZ+"));
                rotXMinusButton = rotationButtons[0];
                rotXPlusButton = rotationButtons[1];
                rotYMinusButton = rotationButtons[2];
                rotYPlusButton = rotationButtons[3];
                rotZMinusButton = rotationButtons[4];
                rotZPlusButton = rotationButtons[5];

                Button[] globalRotationButtons = CreateButtonRow(
                    container.transform,
                    buttonPrefab,
                    ("GlobalRotXMinusButton", "GRX-"),
                    ("GlobalRotXPlusButton", "GRX+"),
                    ("GlobalRotYMinusButton", "GRY-"),
                    ("GlobalRotYPlusButton", "GRY+"),
                    ("GlobalRotZMinusButton", "GRZ-"),
                    ("GlobalRotZPlusButton", "GRZ+"));
                globalRotXMinusButton = globalRotationButtons[0];
                globalRotXPlusButton = globalRotationButtons[1];
                globalRotYMinusButton = globalRotationButtons[2];
                globalRotYPlusButton = globalRotationButtons[3];
                globalRotZMinusButton = globalRotationButtons[4];
                globalRotZPlusButton = globalRotationButtons[5];
            }

            // Buttons
            GameObject buttonContainer = new GameObject("ButtonContainer");
            buttonContainer.transform.SetParent(container.transform, false);
            var buttonContainerRect = buttonContainer.AddComponent<RectTransform>();
            var buttonLayout = buttonContainer.AddComponent<HorizontalLayoutGroup>();
            buttonLayout.spacing = 10;
            buttonLayout.childForceExpandWidth = true;
            AddLayoutElement(buttonContainer, 50);

            Button saveButton = null;
            Button resetButton = null;

            if (buttonPrefab != null)
            {
                // Save Button
                GameObject saveObj = (GameObject)PrefabUtility.InstantiatePrefab(buttonPrefab, buttonContainer.transform);
                saveObj.name = "SaveButton";
                saveButton = saveObj.GetComponent<Button>();
                SetButtonLabel(saveObj, "保存");

                // Reset Button
                GameObject resetObj = (GameObject)PrefabUtility.InstantiatePrefab(buttonPrefab, buttonContainer.transform);
                resetObj.name = "ResetButton";
                resetButton = resetObj.GetComponent<Button>();
                SetButtonLabel(resetObj, "リセット");

                GameObject resetSelectedObj = (GameObject)PrefabUtility.InstantiatePrefab(buttonPrefab, buttonContainer.transform);
                resetSelectedObj.name = "ResetSelectedButton";
                resetSelectedButton = resetSelectedObj.GetComponent<Button>();
                SetButtonLabel(resetSelectedObj, "選択リセット");

                GameObject resetAllObj = (GameObject)PrefabUtility.InstantiatePrefab(buttonPrefab, buttonContainer.transform);
                resetAllObj.name = "ResetAllButton";
                resetAllButton = resetAllObj.GetComponent<Button>();
                SetButtonLabel(resetAllObj, "全リセット");
            }

            // Add TrackingDebugUI component
            var debugUI = panel.AddComponent<TrackingDebugUI>();
            
            // Add TrackingDebugSettings if not present in scene
            if (FindObjectOfType<TrackingDebugSettings>() == null)
            {
                GameObject settingsObj = new GameObject("TrackingDebugSettings");
                settingsObj.AddComponent<TrackingDebugSettings>();
                Undo.RegisterCreatedObjectUndo(settingsObj, "Create TrackingDebugSettings");
            }

            // Assign references via SerializedObject
            SerializedObject so = new SerializedObject(debugUI);
            
            so.FindProperty("_uiPanel").objectReferenceValue = panel;
            so.FindProperty("_objectDropdown").objectReferenceValue = objectDropdown;
            
            so.FindProperty("_posXSlider").objectReferenceValue = posXSlider;
            so.FindProperty("_posYSlider").objectReferenceValue = posYSlider;
            so.FindProperty("_posZSlider").objectReferenceValue = posZSlider;
            so.FindProperty("_posXLabel").objectReferenceValue = posXLabel;
            so.FindProperty("_posYLabel").objectReferenceValue = posYLabel;
            so.FindProperty("_posZLabel").objectReferenceValue = posZLabel;

            so.FindProperty("_rotXSlider").objectReferenceValue = rotXSlider;
            so.FindProperty("_rotYSlider").objectReferenceValue = rotYSlider;
            so.FindProperty("_rotZSlider").objectReferenceValue = rotZSlider;
            so.FindProperty("_rotXLabel").objectReferenceValue = rotXLabel;
            so.FindProperty("_rotYLabel").objectReferenceValue = rotYLabel;
            so.FindProperty("_rotZLabel").objectReferenceValue = rotZLabel;
            
            so.FindProperty("_scaleSlider").objectReferenceValue = scaleSlider;
            so.FindProperty("_scaleLabel").objectReferenceValue = scaleLabel;
            
            so.FindProperty("_thresholdSlider").objectReferenceValue = thresholdSlider;
            so.FindProperty("_thresholdLabel").objectReferenceValue = thresholdLabel;
            
            so.FindProperty("_saveButton").objectReferenceValue = saveButton;
            so.FindProperty("_resetButton").objectReferenceValue = resetButton;
            so.FindProperty("_previousMarkerButton").objectReferenceValue = previousMarkerButton;
            so.FindProperty("_nextMarkerButton").objectReferenceValue = nextMarkerButton;
            so.FindProperty("_cycleStepButton").objectReferenceValue = cycleStepButton;
            so.FindProperty("_resetSelectedButton").objectReferenceValue = resetSelectedButton;
            so.FindProperty("_resetAllButton").objectReferenceValue = resetAllButton;
            so.FindProperty("_posXMinusButton").objectReferenceValue = posXMinusButton;
            so.FindProperty("_posXPlusButton").objectReferenceValue = posXPlusButton;
            so.FindProperty("_posYMinusButton").objectReferenceValue = posYMinusButton;
            so.FindProperty("_posYPlusButton").objectReferenceValue = posYPlusButton;
            so.FindProperty("_posZMinusButton").objectReferenceValue = posZMinusButton;
            so.FindProperty("_posZPlusButton").objectReferenceValue = posZPlusButton;
            so.FindProperty("_rotXMinusButton").objectReferenceValue = rotXMinusButton;
            so.FindProperty("_rotXPlusButton").objectReferenceValue = rotXPlusButton;
            so.FindProperty("_rotYMinusButton").objectReferenceValue = rotYMinusButton;
            so.FindProperty("_rotYPlusButton").objectReferenceValue = rotYPlusButton;
            so.FindProperty("_rotZMinusButton").objectReferenceValue = rotZMinusButton;
            so.FindProperty("_rotZPlusButton").objectReferenceValue = rotZPlusButton;
            so.FindProperty("_globalRotXMinusButton").objectReferenceValue = globalRotXMinusButton;
            so.FindProperty("_globalRotXPlusButton").objectReferenceValue = globalRotXPlusButton;
            so.FindProperty("_globalRotYMinusButton").objectReferenceValue = globalRotYMinusButton;
            so.FindProperty("_globalRotYPlusButton").objectReferenceValue = globalRotYPlusButton;
            so.FindProperty("_globalRotZMinusButton").objectReferenceValue = globalRotZMinusButton;
            so.FindProperty("_globalRotZPlusButton").objectReferenceValue = globalRotZPlusButton;
            so.FindProperty("_stepLabel").objectReferenceValue = stepLabel;
            so.FindProperty("_rotationLabel").objectReferenceValue = rotationLabel;

            // Set slider ranges
            so.FindProperty("_positionMin").floatValue = _positionMin;
            so.FindProperty("_positionMax").floatValue = _positionMax;
            so.FindProperty("_rotationMin").floatValue = _rotationMin;
            so.FindProperty("_rotationMax").floatValue = _rotationMax;
            so.FindProperty("_scaleMin").floatValue = _scaleMin;
            so.FindProperty("_scaleMax").floatValue = _scaleMax;
            so.FindProperty("_thresholdMin").floatValue = _thresholdMin;
            so.FindProperty("_thresholdMax").floatValue = _thresholdMax;

            so.ApplyModifiedProperties();

            // Undo registration
            Undo.RegisterCreatedObjectUndo(panel, "Create Tracking Debug UI");
            Selection.activeGameObject = panel;

            EditorUtility.DisplayDialog("完了", 
                "TrackingDebugUIを生成しました。\n\n" +
                "TrackingDebugUIコンポーネントの参照を確認してください。", "OK");
        }

        private (Slider, TMP_Text) CreateSliderWithLabel(Transform parent, GameObject sliderPrefab, string name, string labelPrefix, float min, float max, string unit = "m")
        {
            GameObject row = new GameObject(name + "Row");
            row.transform.SetParent(parent, false);
            row.AddComponent<RectTransform>();
            
            var rowLayout = row.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 10;
            rowLayout.childForceExpandWidth = false;
            rowLayout.childControlWidth = true;
            AddLayoutElement(row, 40);

            // Label
            GameObject labelObj = new GameObject(name + "Label");
            labelObj.transform.SetParent(row.transform, false);
            var labelRect = labelObj.AddComponent<RectTransform>();
            var label = labelObj.AddComponent<TextMeshProUGUI>();
            label.text = $"{labelPrefix}: 0.000{unit}";
            label.fontSize = 16;
            label.font = ResolveFontAsset();
            label.alignment = TextAlignmentOptions.MidlineLeft;
            var labelLE = labelObj.AddComponent<LayoutElement>();
            labelLE.minWidth = 100;
            labelLE.preferredWidth = 120;

            // Slider
            Slider slider = null;
            if (sliderPrefab != null)
            {
                GameObject sliderObj = (GameObject)PrefabUtility.InstantiatePrefab(sliderPrefab, row.transform);
                sliderObj.name = name;
                slider = sliderObj.GetComponent<Slider>();
                if (slider != null)
                {
                    slider.minValue = min;
                    slider.maxValue = max;
                    slider.value = 0;
                }
                var sliderLE = sliderObj.GetComponent<LayoutElement>();
                if (sliderLE == null) sliderLE = sliderObj.AddComponent<LayoutElement>();
                sliderLE.flexibleWidth = 1;
            }
            else
            {
                // Fallback: create basic slider
                GameObject sliderObj = new GameObject(name);
                sliderObj.transform.SetParent(row.transform, false);
                slider = CreateBasicSlider(sliderObj, min, max);
                var sliderLE = sliderObj.AddComponent<LayoutElement>();
                sliderLE.flexibleWidth = 1;
            }

            return (slider, label);
        }

        private Button[] CreateButtonRow(Transform parent, GameObject buttonPrefab, params (string name, string label)[] buttons)
        {
            GameObject row = new GameObject("AdjustmentButtonRow");
            row.transform.SetParent(parent, false);
            row.AddComponent<RectTransform>();

            var layout = row.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8;
            layout.childForceExpandWidth = true;
            layout.childControlWidth = true;
            AddLayoutElement(row, 44);

            Button[] createdButtons = new Button[buttons.Length];
            for (int i = 0; i < buttons.Length; i++)
            {
                GameObject buttonObj = (GameObject)PrefabUtility.InstantiatePrefab(buttonPrefab, row.transform);
                buttonObj.name = buttons[i].name;
                SetButtonLabel(buttonObj, buttons[i].label);
                createdButtons[i] = buttonObj.GetComponent<Button>();
            }

            return createdButtons;
        }

        private TMP_Text FindChildText(Transform parent, string childName)
        {
            Transform child = parent.Find(childName);
            return child != null ? child.GetComponent<TMP_Text>() : null;
        }

        private Slider CreateBasicSlider(GameObject obj, float min, float max)
        {
            var rect = obj.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(200, 30);

            // Background
            GameObject bg = new GameObject("Background");
            bg.transform.SetParent(obj.transform, false);
            var bgRect = bg.AddComponent<RectTransform>();
            bgRect.anchorMin = new Vector2(0, 0.25f);
            bgRect.anchorMax = new Vector2(1, 0.75f);
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;
            var bgImg = bg.AddComponent<Image>();
            bgImg.color = new Color(0.2f, 0.2f, 0.2f);

            // Fill Area
            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(obj.transform, false);
            var fillAreaRect = fillArea.AddComponent<RectTransform>();
            fillAreaRect.anchorMin = new Vector2(0, 0.25f);
            fillAreaRect.anchorMax = new Vector2(1, 0.75f);
            fillAreaRect.offsetMin = new Vector2(5, 0);
            fillAreaRect.offsetMax = new Vector2(-15, 0);

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            var fillRect = fill.AddComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = new Vector2(0.5f, 1);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            var fillImg = fill.AddComponent<Image>();
            fillImg.color = new Color(0.4f, 0.6f, 1f);

            // Handle
            GameObject handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(obj.transform, false);
            var handleAreaRect = handleArea.AddComponent<RectTransform>();
            handleAreaRect.anchorMin = Vector2.zero;
            handleAreaRect.anchorMax = Vector2.one;
            handleAreaRect.offsetMin = new Vector2(10, 0);
            handleAreaRect.offsetMax = new Vector2(-10, 0);

            GameObject handle = new GameObject("Handle");
            handle.transform.SetParent(handleArea.transform, false);
            var handleRect = handle.AddComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(20, 0);
            var handleImg = handle.AddComponent<Image>();
            handleImg.color = Color.white;

            // Slider component
            var slider = obj.AddComponent<Slider>();
            slider.fillRect = fillRect;
            slider.handleRect = handleRect;
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = 0;

            return slider;
        }

        private void CreateLabel(Transform parent, string name, string text, int fontSize, TextAlignmentOptions alignment)
        {
            GameObject labelObj = new GameObject(name);
            labelObj.transform.SetParent(parent, false);
            labelObj.AddComponent<RectTransform>();
            
            var tmp = labelObj.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.font = ResolveFontAsset();
            tmp.alignment = alignment;
            tmp.color = Color.white;

            var le = labelObj.AddComponent<LayoutElement>();
            le.minHeight = fontSize + 10;
        }

        private void AddLayoutElement(GameObject obj, float minHeight)
        {
            var le = obj.GetComponent<LayoutElement>();
            if (le == null) le = obj.AddComponent<LayoutElement>();
            le.minHeight = minHeight;
        }

        private void SetButtonLabel(GameObject buttonObj, string text)
        {
            var tmpTexts = buttonObj.GetComponentsInChildren<TMP_Text>();
            foreach (var tmp in tmpTexts)
            {
                tmp.font = ResolveFontAsset();
                if (tmp.gameObject.name.Contains("Label") || tmp.gameObject.name.Contains("Text"))
                {
                    tmp.text = text;
                    break;
                }
            }
            
            // Fallback: try first TMP_Text
            if (tmpTexts.Length > 0)
            {
                tmpTexts[0].font = ResolveFontAsset();
                tmpTexts[0].text = text;
            }
        }

        private TMP_FontAsset ResolveFontAsset()
        {
            return Resources.Load<TMP_FontAsset>(TMP_FONT_RESOURCE);
        }

        /// <summary>
        /// 標準のTMP_Dropdownを作成
        /// </summary>
        private TMP_Dropdown CreateStandardDropdown(Transform parent, string name)
        {
            // Dropdown root
            GameObject dropdownObj = new GameObject(name);
            dropdownObj.transform.SetParent(parent, false);
            var dropdownRect = dropdownObj.AddComponent<RectTransform>();
            
            var dropdownBg = dropdownObj.AddComponent<Image>();
            dropdownBg.color = new Color(0.2f, 0.2f, 0.25f, 1f);
            
            var dropdown = dropdownObj.AddComponent<TMP_Dropdown>();
            
            // Label (selected value display)
            GameObject labelObj = new GameObject("Label");
            labelObj.transform.SetParent(dropdownObj.transform, false);
            var labelRect = labelObj.AddComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(10, 0);
            labelRect.offsetMax = new Vector2(-30, 0);
            
            var labelTMP = labelObj.AddComponent<TextMeshProUGUI>();
            labelTMP.text = "Select Marker";
            labelTMP.fontSize = 16;
            labelTMP.font = ResolveFontAsset();
            labelTMP.color = Color.white;
            labelTMP.alignment = TextAlignmentOptions.MidlineLeft;
            
            // Arrow
            GameObject arrowObj = new GameObject("Arrow");
            arrowObj.transform.SetParent(dropdownObj.transform, false);
            var arrowRect = arrowObj.AddComponent<RectTransform>();
            arrowRect.anchorMin = new Vector2(1, 0.5f);
            arrowRect.anchorMax = new Vector2(1, 0.5f);
            arrowRect.sizeDelta = new Vector2(20, 20);
            arrowRect.anchoredPosition = new Vector2(-15, 0);
            
            var arrowImg = arrowObj.AddComponent<Image>();
            arrowImg.color = Color.white;
            
            // Template (dropdown list)
            GameObject templateObj = new GameObject("Template");
            templateObj.transform.SetParent(dropdownObj.transform, false);
            var templateRect = templateObj.AddComponent<RectTransform>();
            templateRect.anchorMin = new Vector2(0, 0);
            templateRect.anchorMax = new Vector2(1, 0);
            templateRect.pivot = new Vector2(0.5f, 1);
            templateRect.anchoredPosition = Vector2.zero;
            templateRect.sizeDelta = new Vector2(0, 150);
            
            var templateBg = templateObj.AddComponent<Image>();
            templateBg.color = new Color(0.15f, 0.15f, 0.2f, 1f);
            
            var scrollRect = templateObj.AddComponent<ScrollRect>();
            
            // Viewport
            GameObject viewportObj = new GameObject("Viewport");
            viewportObj.transform.SetParent(templateObj.transform, false);
            var viewportRect = viewportObj.AddComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = Vector2.zero;
            
            var viewportMask = viewportObj.AddComponent<Mask>();
            viewportMask.showMaskGraphic = false;
            var viewportImg = viewportObj.AddComponent<Image>();
            viewportImg.color = Color.white;
            
            // Content
            GameObject contentObj = new GameObject("Content");
            contentObj.transform.SetParent(viewportObj.transform, false);
            var contentRect = contentObj.AddComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0, 1);
            contentRect.anchorMax = new Vector2(1, 1);
            contentRect.pivot = new Vector2(0.5f, 1);
            contentRect.sizeDelta = new Vector2(0, 0);
            
            // Item template
            GameObject itemObj = new GameObject("Item");
            itemObj.transform.SetParent(contentObj.transform, false);
            var itemRect = itemObj.AddComponent<RectTransform>();
            itemRect.anchorMin = new Vector2(0, 0.5f);
            itemRect.anchorMax = new Vector2(1, 0.5f);
            itemRect.sizeDelta = new Vector2(0, 30);
            
            var itemToggle = itemObj.AddComponent<Toggle>();
            var itemBg = itemObj.AddComponent<Image>();
            itemBg.color = new Color(0.25f, 0.25f, 0.3f, 1f);
            itemToggle.targetGraphic = itemBg;
            
            // Item Background (for highlight)
            GameObject itemBgObj = new GameObject("Item Background");
            itemBgObj.transform.SetParent(itemObj.transform, false);
            var itemBgRect = itemBgObj.AddComponent<RectTransform>();
            itemBgRect.anchorMin = Vector2.zero;
            itemBgRect.anchorMax = Vector2.one;
            itemBgRect.offsetMin = Vector2.zero;
            itemBgRect.offsetMax = Vector2.zero;
            var itemBgImg = itemBgObj.AddComponent<Image>();
            itemBgImg.color = new Color(0.3f, 0.5f, 0.8f, 1f);
            
            // Item Checkmark
            GameObject checkObj = new GameObject("Item Checkmark");
            checkObj.transform.SetParent(itemObj.transform, false);
            var checkRect = checkObj.AddComponent<RectTransform>();
            checkRect.anchorMin = new Vector2(0, 0.5f);
            checkRect.anchorMax = new Vector2(0, 0.5f);
            checkRect.sizeDelta = new Vector2(20, 20);
            checkRect.anchoredPosition = new Vector2(15, 0);
            var checkImg = checkObj.AddComponent<Image>();
            checkImg.color = Color.white;
            
            // Item Label
            GameObject itemLabelObj = new GameObject("Item Label");
            itemLabelObj.transform.SetParent(itemObj.transform, false);
            var itemLabelRect = itemLabelObj.AddComponent<RectTransform>();
            itemLabelRect.anchorMin = Vector2.zero;
            itemLabelRect.anchorMax = Vector2.one;
            itemLabelRect.offsetMin = new Vector2(30, 0);
            itemLabelRect.offsetMax = new Vector2(-10, 0);
            
            var itemLabelTMP = itemLabelObj.AddComponent<TextMeshProUGUI>();
            itemLabelTMP.text = "Option";
            itemLabelTMP.fontSize = 14;
            itemLabelTMP.font = ResolveFontAsset();
            itemLabelTMP.color = Color.white;
            itemLabelTMP.alignment = TextAlignmentOptions.MidlineLeft;
            
            // Configure Toggle
            itemToggle.graphic = itemBgImg;
            
            // Configure ScrollRect
            scrollRect.content = contentRect;
            scrollRect.viewport = viewportRect;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            
            // Configure Dropdown
            dropdown.captionText = labelTMP;
            dropdown.itemText = itemLabelTMP;
            dropdown.template = templateRect;
            
            // Add LayoutElement
            var le = dropdownObj.AddComponent<LayoutElement>();
            le.minHeight = 40;
            le.preferredHeight = 45;
            
            // Hide template initially
            templateObj.SetActive(false);
            
            return dropdown;
        }
    }
}
