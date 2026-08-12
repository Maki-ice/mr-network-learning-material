using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

namespace TryAR.MarkerTracking
{
    /// <summary>
    /// TrackingDebugSettingsのデバッグUI。
    /// VR空間でスライダーを操作してマーカートラッキングパラメータを調整可能。
    /// </summary>
    public class TrackingDebugUI : MonoBehaviour
    {
        private static readonly float[] PositionSteps = { 0.001f, 0.005f, 0.01f, 0.05f };
        private static readonly float[] RotationSteps = { 0.5f, 1f, 5f, 15f };
        private const string FontResourcePath = "Fonts/NotoSansJP-Medium SDF";

        #region Serialized Fields
        [Header("UI Panel")]
        [Tooltip("UIパネルのルートオブジェクト")]
        [SerializeField] private GameObject _uiPanel;
        
        [Header("Object Selector")]
        [Tooltip("調整対象オブジェクトを選択するドロップダウン")]
        [SerializeField] private TMP_Dropdown _objectDropdown;
        
        [Header("Position Offset Sliders")]
        [SerializeField] private Slider _posXSlider;
        [SerializeField] private Slider _posYSlider;
        [SerializeField] private Slider _posZSlider;
        [SerializeField] private TMP_Text _posXLabel;
        [SerializeField] private TMP_Text _posYLabel;
        [SerializeField] private TMP_Text _posZLabel;

        [Header("Rotation Offset Sliders")]
        [SerializeField] private Slider _rotXSlider;
        [SerializeField] private Slider _rotYSlider;
        [SerializeField] private Slider _rotZSlider;
        [SerializeField] private TMP_Text _rotXLabel;
        [SerializeField] private TMP_Text _rotYLabel;
        [SerializeField] private TMP_Text _rotZLabel;
        
        [Header("Scale Slider")]
        [SerializeField] private Slider _scaleSlider;
        [SerializeField] private TMP_Text _scaleLabel;
        
        [Header("Global Threshold Slider")]
        [SerializeField] private Slider _thresholdSlider;
        [SerializeField] private TMP_Text _thresholdLabel;
        
        [Header("Buttons")]
        [SerializeField] private Button _saveButton;
        [SerializeField] private Button _resetButton;
        [SerializeField] private Button _previousMarkerButton;
        [SerializeField] private Button _nextMarkerButton;
        [SerializeField] private Button _cycleStepButton;
        [SerializeField] private Button _resetSelectedButton;
        [SerializeField] private Button _resetAllButton;
        [SerializeField] private Button _posXMinusButton;
        [SerializeField] private Button _posXPlusButton;
        [SerializeField] private Button _posYMinusButton;
        [SerializeField] private Button _posYPlusButton;
        [SerializeField] private Button _posZMinusButton;
        [SerializeField] private Button _posZPlusButton;
        [SerializeField] private Button _rotXMinusButton;
        [SerializeField] private Button _rotXPlusButton;
        [SerializeField] private Button _rotYMinusButton;
        [SerializeField] private Button _rotYPlusButton;
        [SerializeField] private Button _rotZMinusButton;
        [SerializeField] private Button _rotZPlusButton;
        [SerializeField] private Button _globalRotXMinusButton;
        [SerializeField] private Button _globalRotXPlusButton;
        [SerializeField] private Button _globalRotYMinusButton;
        [SerializeField] private Button _globalRotYPlusButton;
        [SerializeField] private Button _globalRotZMinusButton;
        [SerializeField] private Button _globalRotZPlusButton;

        [Header("Step and Rotation Labels")]
        [SerializeField] private TMP_Text _stepLabel;
        [SerializeField] private TMP_Text _rotationLabel;
        
        [Header("Slider Ranges")]
        [SerializeField] private float _positionMin = -0.1f;
        [SerializeField] private float _positionMax = 0.1f;
        [SerializeField] private float _rotationMin = -180f;
        [SerializeField] private float _rotationMax = 180f;
        [SerializeField] private float _scaleMin = 0.1f;
        [SerializeField] private float _scaleMax = 3.0f;
        [SerializeField] private float _thresholdMin = 0.05f;
        [SerializeField] private float _thresholdMax = 1.0f;
        
        [Header("Auto-Find Markers")]
        [Tooltip("シーン内のArUcoMarkerDistanceControlから自動的にマーカーIDを検索")]
        [SerializeField] private bool _autoFindMarkers = true;
        #endregion

        #region Private Fields
        private bool _isInitialized = false;
        private int _selectedMarkerId = -1;
        private List<int> _markerIds = new List<int>();
        private Dictionary<int, string> _markerObjectNames = new Dictionary<int, string>();
        private int _positionStepIndex = 1;
        private int _rotationStepIndex = 1;
        #endregion

        #region Unity Lifecycle
        private void OnEnable()
        {
            if (TrackingDebugSettings.Instance != null)
            {
                TrackingDebugSettings.Instance.OnSettingsChanged += RefreshUI;
            }
        }

        private void OnDisable()
        {
            if (TrackingDebugSettings.Instance != null)
            {
                TrackingDebugSettings.Instance.OnSettingsChanged -= RefreshUI;
            }
        }

        private void Start()
        {
            InitializeUI();
            
            if (_autoFindMarkers)
            {
                FindAndRegisterMarkers();
            }
            
            RefreshUI();
        }
        #endregion

        #region Initialization
        private void InitializeUI()
        {
            EnsureRotationSlidersPresent();

            // Position sliders
            SetSliderRange(_posXSlider, _positionMin, _positionMax);
            SetSliderRange(_posYSlider, _positionMin, _positionMax);
            SetSliderRange(_posZSlider, _positionMin, _positionMax);

            // Rotation sliders
            SetSliderRange(_rotXSlider, _rotationMin, _rotationMax);
            SetSliderRange(_rotYSlider, _rotationMin, _rotationMax);
            SetSliderRange(_rotZSlider, _rotationMin, _rotationMax);
            
            // Scale slider
            SetSliderRange(_scaleSlider, _scaleMin, _scaleMax);
            
            // Threshold slider
            SetSliderRange(_thresholdSlider, _thresholdMin, _thresholdMax);
            
            // Add listeners
            if (_objectDropdown != null)
                _objectDropdown.onValueChanged.AddListener(OnObjectSelected);
            
            if (_posXSlider != null)
                _posXSlider.onValueChanged.AddListener(OnPosXChanged);
            if (_posYSlider != null)
                _posYSlider.onValueChanged.AddListener(OnPosYChanged);
            if (_posZSlider != null)
                _posZSlider.onValueChanged.AddListener(OnPosZChanged);
            if (_rotXSlider != null)
                _rotXSlider.onValueChanged.AddListener(OnRotXChanged);
            if (_rotYSlider != null)
                _rotYSlider.onValueChanged.AddListener(OnRotYChanged);
            if (_rotZSlider != null)
                _rotZSlider.onValueChanged.AddListener(OnRotZChanged);
            
            if (_scaleSlider != null)
                _scaleSlider.onValueChanged.AddListener(OnScaleChanged);
            
            if (_thresholdSlider != null)
                _thresholdSlider.onValueChanged.AddListener(OnThresholdChanged);
            
            if (_saveButton != null)
                _saveButton.onClick.AddListener(OnSaveButtonClicked);
            if (_resetButton != null)
                _resetButton.onClick.AddListener(OnResetButtonClicked);
            if (_previousMarkerButton != null)
                _previousMarkerButton.onClick.AddListener(SelectPreviousMarker);
            if (_nextMarkerButton != null)
                _nextMarkerButton.onClick.AddListener(SelectNextMarker);
            if (_cycleStepButton != null)
                _cycleStepButton.onClick.AddListener(CycleAdjustmentStep);
            if (_resetSelectedButton != null)
                _resetSelectedButton.onClick.AddListener(ResetSelectedMarkerOffset);
            if (_resetAllButton != null)
                _resetAllButton.onClick.AddListener(ResetAllTrackingOffsets);
            if (_posXMinusButton != null)
                _posXMinusButton.onClick.AddListener(() => AdjustSelectedMarkerPosition(Vector3.left));
            if (_posXPlusButton != null)
                _posXPlusButton.onClick.AddListener(() => AdjustSelectedMarkerPosition(Vector3.right));
            if (_posYMinusButton != null)
                _posYMinusButton.onClick.AddListener(() => AdjustSelectedMarkerPosition(Vector3.down));
            if (_posYPlusButton != null)
                _posYPlusButton.onClick.AddListener(() => AdjustSelectedMarkerPosition(Vector3.up));
            if (_posZMinusButton != null)
                _posZMinusButton.onClick.AddListener(() => AdjustSelectedMarkerPosition(Vector3.back));
            if (_posZPlusButton != null)
                _posZPlusButton.onClick.AddListener(() => AdjustSelectedMarkerPosition(Vector3.forward));
            if (_rotXMinusButton != null)
                _rotXMinusButton.onClick.AddListener(() => AdjustSelectedMarkerRotation(Vector3.left));
            if (_rotXPlusButton != null)
                _rotXPlusButton.onClick.AddListener(() => AdjustSelectedMarkerRotation(Vector3.right));
            if (_rotYMinusButton != null)
                _rotYMinusButton.onClick.AddListener(() => AdjustSelectedMarkerRotation(Vector3.down));
            if (_rotYPlusButton != null)
                _rotYPlusButton.onClick.AddListener(() => AdjustSelectedMarkerRotation(Vector3.up));
            if (_rotZMinusButton != null)
                _rotZMinusButton.onClick.AddListener(() => AdjustSelectedMarkerRotation(Vector3.back));
            if (_rotZPlusButton != null)
                _rotZPlusButton.onClick.AddListener(() => AdjustSelectedMarkerRotation(Vector3.forward));
            if (_globalRotXMinusButton != null)
                _globalRotXMinusButton.onClick.AddListener(() => AdjustGlobalRotation(Vector3.left));
            if (_globalRotXPlusButton != null)
                _globalRotXPlusButton.onClick.AddListener(() => AdjustGlobalRotation(Vector3.right));
            if (_globalRotYMinusButton != null)
                _globalRotYMinusButton.onClick.AddListener(() => AdjustGlobalRotation(Vector3.down));
            if (_globalRotYPlusButton != null)
                _globalRotYPlusButton.onClick.AddListener(() => AdjustGlobalRotation(Vector3.up));
            if (_globalRotZMinusButton != null)
                _globalRotZMinusButton.onClick.AddListener(() => AdjustGlobalRotation(Vector3.back));
            if (_globalRotZPlusButton != null)
                _globalRotZPlusButton.onClick.AddListener(() => AdjustGlobalRotation(Vector3.forward));

            _isInitialized = true;
        }

        private void SetSliderRange(Slider slider, float min, float max)
        {
            if (slider != null)
            {
                slider.minValue = min;
                slider.maxValue = max;
            }
        }

        private void EnsureRotationSlidersPresent()
        {
            Transform searchRoot = _uiPanel != null ? _uiPanel.transform : transform;
            _rotXSlider ??= FindChildComponent<Slider>(searchRoot, "RotXSlider");
            _rotYSlider ??= FindChildComponent<Slider>(searchRoot, "RotYSlider");
            _rotZSlider ??= FindChildComponent<Slider>(searchRoot, "RotZSlider");
            _rotXLabel ??= FindChildComponent<TMP_Text>(searchRoot, "RotXSliderLabel");
            _rotYLabel ??= FindChildComponent<TMP_Text>(searchRoot, "RotYSliderLabel");
            _rotZLabel ??= FindChildComponent<TMP_Text>(searchRoot, "RotZSliderLabel");

            if (_rotXSlider != null && _rotYSlider != null && _rotZSlider != null)
            {
                return;
            }

            Transform parent = ResolveRotationSliderParent();
            int insertIndex = _rotationLabel != null && _rotationLabel.transform.parent == parent
                ? _rotationLabel.transform.GetSiblingIndex()
                : parent.childCount;

            if (_rotXSlider == null)
            {
                (_rotXSlider, _rotXLabel) = CreateRuntimeSliderRow(parent, "RotXSlider", "RX", insertIndex++);
            }

            if (_rotYSlider == null)
            {
                (_rotYSlider, _rotYLabel) = CreateRuntimeSliderRow(parent, "RotYSlider", "RY", insertIndex++);
            }

            if (_rotZSlider == null)
            {
                (_rotZSlider, _rotZLabel) = CreateRuntimeSliderRow(parent, "RotZSlider", "RZ", insertIndex++);
            }
        }

        private Transform ResolveRotationSliderParent()
        {
            if (_rotationLabel != null && _rotationLabel.transform.parent != null)
            {
                return _rotationLabel.transform.parent;
            }

            if (_scaleSlider != null && _scaleSlider.transform.parent != null && _scaleSlider.transform.parent.parent != null)
            {
                return _scaleSlider.transform.parent.parent;
            }

            if (_uiPanel != null)
            {
                VerticalLayoutGroup layout = _uiPanel.GetComponentInChildren<VerticalLayoutGroup>();
                if (layout != null)
                {
                    return layout.transform;
                }

                return _uiPanel.transform;
            }

            return transform;
        }

        private (Slider slider, TMP_Text label) CreateRuntimeSliderRow(Transform parent, string sliderName, string labelPrefix, int siblingIndex)
        {
            GameObject row = new GameObject(sliderName + "Row", typeof(RectTransform));
            row.transform.SetParent(parent, false);
            row.transform.SetSiblingIndex(Mathf.Clamp(siblingIndex, 0, parent.childCount - 1));

            HorizontalLayoutGroup rowLayout = row.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 10f;
            rowLayout.childForceExpandWidth = false;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;

            LayoutElement rowElement = row.AddComponent<LayoutElement>();
            rowElement.minHeight = 40f;
            rowElement.preferredHeight = 44f;

            GameObject labelObject = new GameObject(sliderName + "Label", typeof(RectTransform));
            labelObject.transform.SetParent(row.transform, false);
            TMP_Text label = labelObject.AddComponent<TextMeshProUGUI>();
            label.text = $"{labelPrefix}: 0.000deg";
            label.font = ResolveFontAsset();
            label.fontSize = 16f;
            label.color = Color.white;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            LayoutElement labelElement = labelObject.AddComponent<LayoutElement>();
            labelElement.minWidth = 100f;
            labelElement.preferredWidth = 120f;

            Slider slider = CreateRuntimeSlider(sliderName, row.transform);
            LayoutElement sliderElement = slider.gameObject.AddComponent<LayoutElement>();
            sliderElement.flexibleWidth = 1f;
            sliderElement.minWidth = 180f;

            return (slider, label);
        }

        private Slider CreateRuntimeSlider(string sliderName, Transform parent)
        {
            GameObject sliderObject = new GameObject(sliderName, typeof(RectTransform));
            sliderObject.transform.SetParent(parent, false);
            RectTransform sliderRect = sliderObject.GetComponent<RectTransform>();
            sliderRect.sizeDelta = new Vector2(220f, 28f);

            GameObject background = new GameObject("Background", typeof(RectTransform));
            background.transform.SetParent(sliderObject.transform, false);
            RectTransform backgroundRect = background.GetComponent<RectTransform>();
            backgroundRect.anchorMin = new Vector2(0f, 0.25f);
            backgroundRect.anchorMax = new Vector2(1f, 0.75f);
            backgroundRect.offsetMin = Vector2.zero;
            backgroundRect.offsetMax = Vector2.zero;
            Image backgroundImage = background.AddComponent<Image>();
            backgroundImage.color = new Color(0.12f, 0.12f, 0.12f, 0.75f);

            GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(sliderObject.transform, false);
            RectTransform fillAreaRect = fillArea.GetComponent<RectTransform>();
            fillAreaRect.anchorMin = new Vector2(0f, 0.25f);
            fillAreaRect.anchorMax = new Vector2(1f, 0.75f);
            fillAreaRect.offsetMin = new Vector2(8f, 0f);
            fillAreaRect.offsetMax = new Vector2(-8f, 0f);

            GameObject fill = new GameObject("Fill", typeof(RectTransform));
            fill.transform.SetParent(fillArea.transform, false);
            RectTransform fillRect = fill.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = new Vector2(0.5f, 1f);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            Image fillImage = fill.AddComponent<Image>();
            fillImage.color = new Color(0.78f, 0.82f, 0.86f, 0.95f);

            GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(sliderObject.transform, false);
            RectTransform handleAreaRect = handleArea.GetComponent<RectTransform>();
            handleAreaRect.anchorMin = Vector2.zero;
            handleAreaRect.anchorMax = Vector2.one;
            handleAreaRect.offsetMin = new Vector2(8f, 0f);
            handleAreaRect.offsetMax = new Vector2(-8f, 0f);

            GameObject handle = new GameObject("Handle", typeof(RectTransform));
            handle.transform.SetParent(handleArea.transform, false);
            RectTransform handleRect = handle.GetComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(18f, 18f);
            Image handleImage = handle.AddComponent<Image>();
            handleImage.color = new Color(0.86f, 0.88f, 0.9f, 1f);

            Slider slider = sliderObject.AddComponent<Slider>();
            slider.fillRect = fillRect;
            slider.handleRect = handleRect;
            slider.targetGraphic = handleImage;
            slider.minValue = _rotationMin;
            slider.maxValue = _rotationMax;
            slider.value = 0f;
            return slider;
        }

        private TMP_FontAsset ResolveFontAsset()
        {
            return Resources.Load<TMP_FontAsset>(FontResourcePath);
        }

        private static T FindChildComponent<T>(Transform root, string childName) where T : Component
        {
            if (root == null)
            {
                return null;
            }

            foreach (T component in root.GetComponentsInChildren<T>(true))
            {
                if (component.gameObject.name == childName || component.gameObject.name == childName + "Label")
                {
                    return component;
                }
            }

            return null;
        }

        /// <summary>
        /// シーン内のArUcoTrackingAppCoordinatorからマーカーとオブジェクトを取得して登録
        /// </summary>
        public void FindAndRegisterMarkers()
        {
            _markerIds.Clear();
            _markerObjectNames.Clear();
            
            // ArUcoTrackingAppCoordinatorから直接マーカー情報を取得
            if (ArUcoTrackingAppCoordinator.Instance != null)
            {
                foreach (var pair in ArUcoTrackingAppCoordinator.Instance.MarkerGameObjectPairs)
                {
                    if (pair.gameObject != null && !_markerIds.Contains(pair.markerId))
                    {
                        _markerIds.Add(pair.markerId);
                        _markerObjectNames[pair.markerId] = pair.gameObject.name;
                        
                        // TrackingDebugSettingsに登録
                        if (TrackingDebugSettings.Instance != null)
                        {
                            TrackingDebugSettings.Instance.GetOrCreateSettingsForMarker(pair.markerId);
                        }
                    }
                }
                Debug.Log($"[TrackingDebugUI] ArUcoTrackingAppCoordinatorから{_markerIds.Count}個のマーカーを取得");
            }
            else
            {
                Debug.LogWarning("[TrackingDebugUI] ArUcoTrackingAppCoordinator.Instance が見つかりません");
                
                // フォールバック: ArUcoMarkerDistanceControlから検索
                var controls = FindObjectsOfType<ArUcoMarkerDistanceControl>();
                foreach (var control in controls)
                {
                    int markerId = TryParseMarkerIdFromName(control.gameObject.name);
                    if (markerId >= 0 && !_markerIds.Contains(markerId))
                    {
                        _markerIds.Add(markerId);
                        _markerObjectNames[markerId] = control.gameObject.name;
                        
                        if (TrackingDebugSettings.Instance != null)
                        {
                            TrackingDebugSettings.Instance.GetOrCreateSettingsForMarker(markerId);
                        }
                    }
                }
            }
            
            // TrackingDebugSettingsから既存のマーカーIDも追加
            if (TrackingDebugSettings.Instance != null)
            {
                foreach (var settings in TrackingDebugSettings.Instance.PerObjectSettings)
                {
                    if (!_markerIds.Contains(settings.markerId))
                    {
                        _markerIds.Add(settings.markerId);
                        if (!_markerObjectNames.ContainsKey(settings.markerId))
                        {
                            _markerObjectNames[settings.markerId] = $"Marker {settings.markerId}";
                        }
                    }
                }
            }
            
            _markerIds.Sort();
            UpdateDropdownOptions();
            
            Debug.Log($"[TrackingDebugUI] 合計 {_markerIds.Count} 個のマーカーを登録");
        }

        private int TryParseMarkerIdFromName(string name)
        {
            // 名前に含まれる数字を抽出（例: "ONU_Marker0" -> 0）
            string digits = "";
            foreach (char c in name)
            {
                if (char.IsDigit(c))
                {
                    digits += c;
                }
            }
            
            if (int.TryParse(digits, out int id))
            {
                return id;
            }
            return -1;
        }

        private void UpdateDropdownOptions()
        {
            if (_markerIds.Count > 0 && !_markerIds.Contains(_selectedMarkerId))
            {
                _selectedMarkerId = _markerIds[0];
            }

            if (_objectDropdown == null)
            {
                return;
            }
            
            _objectDropdown.ClearOptions();
            var options = new List<string>();
            
            foreach (int id in _markerIds)
            {
                // オブジェクト名がある場合はそれを表示、なければ「Marker X」
                string displayName = _markerObjectNames.ContainsKey(id) 
                    ? $"{_markerObjectNames[id]} (ID:{id})" 
                    : $"Marker {id}";
                options.Add(displayName);
            }
            
            if (options.Count == 0)
            {
                options.Add("マーカーが見つかりません");
            }
            
            _objectDropdown.AddOptions(options);
            _objectDropdown.RefreshShownValue();
            
            int selectedIndex = _markerIds.IndexOf(_selectedMarkerId);
            if (selectedIndex >= 0)
            {
                _objectDropdown.SetValueWithoutNotify(selectedIndex);
                _objectDropdown.RefreshShownValue();
            }

            Debug.Log($"[TrackingDebugUI] Dropdown updated with {options.Count} options, selected: {_selectedMarkerId}");
        }
        #endregion

        #region UI Callbacks
        private void OnObjectSelected(int index)
        {
            Debug.Log($"[TrackingDebugUI] OnObjectSelected called with index: {index}");
            if (index >= 0 && index < _markerIds.Count)
            {
                _selectedMarkerId = _markerIds[index];
                RefreshUI();
            }
        }

        private void OnPosXChanged(float value)
        {
            if (!_isInitialized || _selectedMarkerId < 0) return;
            UpdatePositionOffset();
            UpdateLabel(_posXLabel, "X", value, "m");
        }

        private void OnPosYChanged(float value)
        {
            if (!_isInitialized || _selectedMarkerId < 0) return;
            UpdatePositionOffset();
            UpdateLabel(_posYLabel, "Y", value, "m");
        }

        private void OnPosZChanged(float value)
        {
            if (!_isInitialized || _selectedMarkerId < 0) return;
            UpdatePositionOffset();
            UpdateLabel(_posZLabel, "Z", value, "m");
        }

        private void UpdatePositionOffset()
        {
            if (TrackingDebugSettings.Instance == null || _selectedMarkerId < 0) return;
            
            Vector3 offset = new Vector3(
                _posXSlider != null ? _posXSlider.value : 0f,
                _posYSlider != null ? _posYSlider.value : 0f,
                _posZSlider != null ? _posZSlider.value : 0f
            );
            
            TrackingDebugSettings.Instance.SetPositionOffset(_selectedMarkerId, offset);
        }

        private void OnRotXChanged(float value)
        {
            if (!_isInitialized || _selectedMarkerId < 0) return;
            UpdateRotationOffset();
            UpdateLabel(_rotXLabel, "RX", value, "deg");
        }

        private void OnRotYChanged(float value)
        {
            if (!_isInitialized || _selectedMarkerId < 0) return;
            UpdateRotationOffset();
            UpdateLabel(_rotYLabel, "RY", value, "deg");
        }

        private void OnRotZChanged(float value)
        {
            if (!_isInitialized || _selectedMarkerId < 0) return;
            UpdateRotationOffset();
            UpdateLabel(_rotZLabel, "RZ", value, "deg");
        }

        private void UpdateRotationOffset()
        {
            if (TrackingDebugSettings.Instance == null || _selectedMarkerId < 0) return;

            Vector3 offset = new Vector3(
                _rotXSlider != null ? _rotXSlider.value : 0f,
                _rotYSlider != null ? _rotYSlider.value : 0f,
                _rotZSlider != null ? _rotZSlider.value : 0f
            );

            TrackingDebugSettings.Instance.SetRotationOffset(_selectedMarkerId, offset);
        }

        private void OnScaleChanged(float value)
        {
            if (!_isInitialized || _selectedMarkerId < 0) return;
            if (TrackingDebugSettings.Instance != null)
            {
                TrackingDebugSettings.Instance.SetScale(_selectedMarkerId, value);
            }
            UpdateLabel(_scaleLabel, "Scale", value, "x");
        }

        private void OnThresholdChanged(float value)
        {
            if (!_isInitialized) return;
            if (TrackingDebugSettings.Instance != null)
            {
                TrackingDebugSettings.Instance.GlobalMarkerDistanceThreshold = value;
            }
            UpdateLabel(_thresholdLabel, "Threshold", value, "m");
        }

        private void OnSaveButtonClicked()
        {
            // 永続保存は行わず、現在値を Inspector 転記用にログ出力する。
            if (TrackingDebugSettings.Instance != null)
            {
                TrackingDebugSettings.Instance.LogCurrentSettings();
            }

            if (OffsetCalibration.Instance != null)
            {
                OffsetCalibration.Instance.LogCurrentOffsets();
            }

            Debug.Log("[TrackingDebugUI] Current offsets logged. Copy them into the Inspector.");
        }

        private void OnResetButtonClicked()
        {
            if (TrackingDebugSettings.Instance != null)
            {
                TrackingDebugSettings.Instance.ResetToDefaults();
                if (OffsetCalibration.Instance != null)
                {
                    OffsetCalibration.Instance.ResetToZero();
                }
                RefreshUI();
                Debug.Log("[TrackingDebugUI] Settings reset to defaults.");
            }
        }
        #endregion

        #region UI Refresh
        /// <summary>
        /// TrackingDebugSettingsの現在値をUIに反映
        /// </summary>
        private void RefreshUI()
        {
            if (TrackingDebugSettings.Instance == null) return;

            _isInitialized = false; // Prevent callbacks during refresh
            
            // Global threshold
            if (_thresholdSlider != null)
            {
                _thresholdSlider.value = TrackingDebugSettings.Instance.GlobalMarkerDistanceThreshold;
                UpdateLabel(_thresholdLabel, "Threshold", _thresholdSlider.value, "m");
            }
            
            // Per-object settings
            UpdateStepLabels();
            UpdateRotationLabel();

            if (_selectedMarkerId >= 0)
            {
                var settings = TrackingDebugSettings.Instance.GetSettingsForMarker(_selectedMarkerId);
                if (settings != null)
                {
                    SetSliderValueWithoutNotify(_posXSlider, settings.positionOffset.x);
                    SetSliderValueWithoutNotify(_posYSlider, settings.positionOffset.y);
                    SetSliderValueWithoutNotify(_posZSlider, settings.positionOffset.z);
                    SetSliderValueWithoutNotify(_rotXSlider, settings.rotationOffset.x);
                    SetSliderValueWithoutNotify(_rotYSlider, settings.rotationOffset.y);
                    SetSliderValueWithoutNotify(_rotZSlider, settings.rotationOffset.z);
                    SetSliderValueWithoutNotify(_scaleSlider, settings.scale);

                    UpdateLabel(_posXLabel, "X", settings.positionOffset.x, "m");
                    UpdateLabel(_posYLabel, "Y", settings.positionOffset.y, "m");
                    UpdateLabel(_posZLabel, "Z", settings.positionOffset.z, "m");
                    UpdateLabel(_rotXLabel, "RX", settings.rotationOffset.x, "deg");
                    UpdateLabel(_rotYLabel, "RY", settings.rotationOffset.y, "deg");
                    UpdateLabel(_rotZLabel, "RZ", settings.rotationOffset.z, "deg");
                    UpdateLabel(_scaleLabel, "Scale", settings.scale, "x");
                }
                else
                {
                    // Default values
                    SetSliderValueWithoutNotify(_posXSlider, 0f);
                    SetSliderValueWithoutNotify(_posYSlider, 0f);
                    SetSliderValueWithoutNotify(_posZSlider, 0f);
                    SetSliderValueWithoutNotify(_rotXSlider, 0f);
                    SetSliderValueWithoutNotify(_rotYSlider, 0f);
                    SetSliderValueWithoutNotify(_rotZSlider, 0f);
                    SetSliderValueWithoutNotify(_scaleSlider, 1f);

                    UpdateLabel(_posXLabel, "X", 0f, "m");
                    UpdateLabel(_posYLabel, "Y", 0f, "m");
                    UpdateLabel(_posZLabel, "Z", 0f, "m");
                    UpdateLabel(_rotXLabel, "RX", 0f, "deg");
                    UpdateLabel(_rotYLabel, "RY", 0f, "deg");
                    UpdateLabel(_rotZLabel, "RZ", 0f, "deg");
                    UpdateLabel(_scaleLabel, "Scale", 1f, "x");
                }
            }
            
            _isInitialized = true;
        }

        private void SetSliderValueWithoutNotify(Slider slider, float value)
        {
            if (slider != null)
            {
                slider.SetValueWithoutNotify(value);
            }
        }

        private void UpdateLabel(TMP_Text label, string prefix, float value, string suffix)
        {
            if (label != null)
            {
                label.text = $"{prefix}: {value:F3}{suffix}";
            }
        }

        private void UpdateStepLabels()
        {
            if (_stepLabel != null)
            {
                _stepLabel.text = $"調整幅: {PositionSteps[_positionStepIndex]:0.###}m / {RotationSteps[_rotationStepIndex]:0.#}度";
            }
        }

        private void UpdateRotationLabel()
        {
            if (_rotationLabel == null)
            {
                return;
            }

            Vector3 rotationOffset = Vector3.zero;
            if (_selectedMarkerId >= 0 && TrackingDebugSettings.Instance != null)
            {
                TrackingDebugSettings.ObjectSettings settings = TrackingDebugSettings.Instance.GetSettingsForMarker(_selectedMarkerId);
                if (settings != null)
                {
                    rotationOffset = settings.rotationOffset;
                }
            }

            _rotationLabel.text = $"Rot X:{rotationOffset.x:+0.0;-0.0;0.0} Y:{rotationOffset.y:+0.0;-0.0;0.0} Z:{rotationOffset.z:+0.0;-0.0;0.0} deg";
        }
        #endregion

        #region Public Methods
        /// <summary>
        /// UIパネルを表示
        /// </summary>
        public void ShowUI()
        {
            if (_uiPanel != null)
            {
                _uiPanel.SetActive(true);
                RefreshUI();
            }
        }

        /// <summary>
        /// UIパネルを非表示
        /// </summary>
        public void HideUI()
        {
            if (_uiPanel != null)
            {
                _uiPanel.SetActive(false);
            }
        }

        /// <summary>
        /// UIパネルの表示/非表示を切り替え
        /// </summary>
        public void ToggleUI()
        {
            if (_uiPanel != null)
            {
                bool newState = !_uiPanel.activeSelf;
                _uiPanel.SetActive(newState);
                if (newState)
                {
                    RefreshUI();
                }
            }
        }

        /// <summary>
        /// 手動でマーカーIDを追加
        /// </summary>
        public void AddMarkerId(int markerId)
        {
            if (!_markerIds.Contains(markerId))
            {
                _markerIds.Add(markerId);
                _markerIds.Sort();
                if (!_markerObjectNames.ContainsKey(markerId))
                {
                    _markerObjectNames[markerId] = $"Marker {markerId}";
                }

                if (_selectedMarkerId < 0)
                {
                    _selectedMarkerId = markerId;
                }

                UpdateDropdownOptions();

                if (TrackingDebugSettings.Instance != null)
                {
                    TrackingDebugSettings.Instance.GetOrCreateSettingsForMarker(markerId);
                }
            }
        }

        public void SelectPreviousMarker()
        {
            SelectMarkerRelative(-1);
        }

        public void SelectNextMarker()
        {
            SelectMarkerRelative(1);
        }

        public void CycleAdjustmentStep()
        {
            _positionStepIndex = (_positionStepIndex + 1) % PositionSteps.Length;
            _rotationStepIndex = (_rotationStepIndex + 1) % RotationSteps.Length;
            RefreshUI();
        }

        public void AdjustSelectedMarkerPosition(Vector3 direction)
        {
            if (!TryEnsureSelectedMarker() || TrackingDebugSettings.Instance == null)
            {
                return;
            }

            Vector3 normalizedDirection = NormalizeAxisDirection(direction);
            if (normalizedDirection == Vector3.zero)
            {
                return;
            }

            TrackingDebugSettings.ObjectSettings settings = TrackingDebugSettings.Instance.GetOrCreateSettingsForMarker(_selectedMarkerId);
            Vector3 offset = settings.positionOffset + normalizedDirection * PositionSteps[_positionStepIndex];
            TrackingDebugSettings.Instance.SetPositionOffset(_selectedMarkerId, offset);
            RefreshUI();
        }

        public void AdjustGlobalRotation(Vector3 axis)
        {
            Vector3 normalizedAxis = NormalizeAxisDirection(axis);
            if (normalizedAxis == Vector3.zero)
            {
                return;
            }

            OffsetCalibration calibration = EnsureOffsetCalibration();
            calibration.RotationOffset += normalizedAxis * RotationSteps[_rotationStepIndex];
            RefreshUI();
        }

        public void AdjustSelectedMarkerRotation(Vector3 axis)
        {
            if (!TryEnsureSelectedMarker() || TrackingDebugSettings.Instance == null)
            {
                return;
            }

            Vector3 normalizedAxis = NormalizeAxisDirection(axis);
            if (normalizedAxis == Vector3.zero)
            {
                return;
            }

            TrackingDebugSettings.ObjectSettings settings = TrackingDebugSettings.Instance.GetOrCreateSettingsForMarker(_selectedMarkerId);
            Vector3 offset = settings.rotationOffset + normalizedAxis * RotationSteps[_rotationStepIndex];
            TrackingDebugSettings.Instance.SetRotationOffset(_selectedMarkerId, offset);
            RefreshUI();
        }

        public void ResetSelectedMarkerOffset()
        {
            if (!TryEnsureSelectedMarker() || TrackingDebugSettings.Instance == null)
            {
                return;
            }

            TrackingDebugSettings.Instance.SetPositionOffset(_selectedMarkerId, Vector3.zero);
            TrackingDebugSettings.Instance.SetRotationOffset(_selectedMarkerId, Vector3.zero);
            RefreshUI();
        }

        public void ResetAllTrackingOffsets()
        {
            if (TrackingDebugSettings.Instance != null)
            {
                TrackingDebugSettings.Instance.ResetAllPositionOffsets();
            }

            if (OffsetCalibration.Instance != null)
            {
                OffsetCalibration.Instance.ResetToZero();
            }

            RefreshUI();
        }

        private void SelectMarkerRelative(int delta)
        {
            if (_markerIds.Count == 0)
            {
                FindAndRegisterMarkers();
            }

            if (_markerIds.Count == 0)
            {
                _selectedMarkerId = -1;
                RefreshUI();
                return;
            }

            int selectedIndex = _markerIds.IndexOf(_selectedMarkerId);
            if (selectedIndex < 0)
            {
                selectedIndex = 0;
            }
            else
            {
                selectedIndex = (selectedIndex + delta + _markerIds.Count) % _markerIds.Count;
            }

            _selectedMarkerId = _markerIds[selectedIndex];
            if (_objectDropdown != null)
            {
                _objectDropdown.SetValueWithoutNotify(selectedIndex);
                _objectDropdown.RefreshShownValue();
            }

            RefreshUI();
        }

        private bool TryEnsureSelectedMarker()
        {
            if (_selectedMarkerId >= 0)
            {
                return true;
            }

            if (_markerIds.Count == 0)
            {
                FindAndRegisterMarkers();
            }

            if (_markerIds.Count == 0)
            {
                return false;
            }

            _selectedMarkerId = _markerIds[0];
            return true;
        }

        private static Vector3 NormalizeAxisDirection(Vector3 value)
        {
            if (value == Vector3.zero)
            {
                return Vector3.zero;
            }

            return value.normalized;
        }

        private OffsetCalibration EnsureOffsetCalibration()
        {
            if (OffsetCalibration.Instance != null)
            {
                return OffsetCalibration.Instance;
            }

            GameObject calibrationObject = new GameObject("OffsetCalibration");
            return calibrationObject.AddComponent<OffsetCalibration>();
        }
        #endregion
    }
}
