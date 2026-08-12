using System.Collections.Generic;
using Oculus.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace TryAR.MarkerTracking
{
    public class RuntimeOffsetAdjustmentPanel : MonoBehaviour
    {
        private static readonly float[] PositionSteps = { 0.001f, 0.005f, 0.01f, 0.05f };
        private static readonly float[] RotationSteps = { 0.5f, 1f, 5f, 15f };

        [SerializeField] private Vector3 _panelLocalPosition = new Vector3(0.45f, 1.35f, 1.1f);
        [SerializeField] private Vector3 _panelLocalEulerAngles = new Vector3(0f, -25f, 0f);
        [SerializeField] private float _panelScale = 0.0012f;
        [SerializeField] private bool _startVisible = true;
        [SerializeField] private bool _preferMetaPointableInput = true;
        [SerializeField] private TMP_FontAsset _fontAsset;
        [SerializeField] private string _fontResourcePath = "Fonts/NotoSansJP-Medium SDF";

        private TrackingDebugSettings _settings;
        private GameObject _panelRoot;
        private TMP_Text _titleText;
        private TMP_Text _markerText;
        private TMP_Text _stepText;
        private TMP_Text _posText;
        private TMP_Text _rotText;
        private TMP_Text _statusText;
        private Camera _eventCamera;
        private readonly List<int> _markerIds = new List<int>();
        private int _selectedMarkerIndex;
        private int _positionStepIndex = 1;
        private int _rotationStepIndex = 1;
        private bool _registeredFromCoordinator;
        private bool _subscribed;

        public static RuntimeOffsetAdjustmentPanel EnsurePanel(TrackingDebugSettings settings)
        {
            if (settings == null)
            {
                return null;
            }

            RuntimeOffsetAdjustmentPanel panel = settings.GetComponent<RuntimeOffsetAdjustmentPanel>();
            if (panel == null)
            {
                panel = settings.gameObject.AddComponent<RuntimeOffsetAdjustmentPanel>();
            }

            panel._settings = settings;
            panel.TrySubscribe();
            return panel;
        }

        private void Awake()
        {
            if (_settings == null)
            {
                _settings = TrackingDebugSettings.Instance;
            }
        }

        private void Start()
        {
            TrySubscribe();
            BuildPanel();
            EnsureOffsetCalibration();
            RefreshMarkerList();
            SetVisible(_startVisible);
            RefreshLabels();
        }

        private void OnEnable()
        {
            TrySubscribe();
        }

        private void OnDisable()
        {
            if (_settings != null && _subscribed)
            {
                _settings.OnSettingsChanged -= RefreshLabels;
                _subscribed = false;
            }
        }

        private void TrySubscribe()
        {
            if (_subscribed)
            {
                return;
            }

            if (_settings == null)
            {
                _settings = TrackingDebugSettings.Instance;
            }

            if (_settings != null)
            {
                _settings.OnSettingsChanged += RefreshLabels;
                _subscribed = true;
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F8))
            {
                ToggleVisible();
            }
        }

        private void BuildPanel()
        {
            if (_panelRoot != null)
            {
                return;
            }

            EnsureEventSystem();

            _panelRoot = new GameObject("RuntimeOffsetAdjustmentPanel", typeof(RectTransform));
            _panelRoot.transform.SetParent(transform, false);
            _panelRoot.transform.localPosition = _panelLocalPosition;
            _panelRoot.transform.localEulerAngles = _panelLocalEulerAngles;
            _panelRoot.transform.localScale = Vector3.one * _panelScale;
            _eventCamera = ResolveEventCamera();

            Canvas canvas = _panelRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 120;
            canvas.worldCamera = _eventCamera;
            _panelRoot.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 12f;
            _panelRoot.AddComponent<GraphicRaycaster>();
            PointableCanvas pointableCanvas = _panelRoot.AddComponent<PointableCanvas>();
            pointableCanvas.InjectCanvas(canvas);
            CanvasGroup canvasGroup = _panelRoot.AddComponent<CanvasGroup>();
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;

            RectTransform rootRect = _panelRoot.GetComponent<RectTransform>();
            rootRect.sizeDelta = new Vector2(760f, 660f);

            Image background = _panelRoot.AddComponent<Image>();
            background.color = new Color(0.035f, 0.045f, 0.055f, 0.94f);

            VerticalLayoutGroup layout = _panelRoot.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 22, 22);
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;

            _titleText = CreateText("オフセット調整", 30, TextAlignmentOptions.Center, 42);
            _markerText = CreateText("Marker: -", 22, TextAlignmentOptions.Center, 32);
            _stepText = CreateText("調整幅: -", 20, TextAlignmentOptions.Center, 30);
            _posText = CreateText("Pos: -", 20, TextAlignmentOptions.Center, 32);
            _rotText = CreateText("Rot: -", 20, TextAlignmentOptions.Center, 32);

            CreateButtonRow(
                ("前", SelectPreviousMarker),
                ("次", SelectNextMarker),
                ("幅", CycleStep));

            CreateAxisRow("X", () => AdjustPosition(Vector3.left), () => AdjustPosition(Vector3.right));
            CreateAxisRow("Y", () => AdjustPosition(Vector3.down), () => AdjustPosition(Vector3.up));
            CreateAxisRow("Z", () => AdjustPosition(Vector3.back), () => AdjustPosition(Vector3.forward));

            CreateButtonRow(
                ("RX-", () => AdjustRotation(new Vector3(-1f, 0f, 0f))),
                ("RX+", () => AdjustRotation(new Vector3(1f, 0f, 0f))),
                ("RY-", () => AdjustRotation(new Vector3(0f, -1f, 0f))),
                ("RY+", () => AdjustRotation(new Vector3(0f, 1f, 0f))),
                ("RZ-", () => AdjustRotation(new Vector3(0f, 0f, -1f))),
                ("RZ+", () => AdjustRotation(new Vector3(0f, 0f, 1f))));

            CreateButtonRow(
                ("ログ出力", LogOffsets),
                ("選択リセット", ZeroSelectedMarker),
                ("全リセット", ZeroAllOffsets),
                ("閉じる", ToggleVisible));

            _statusText = CreateText("準備完了", 18, TextAlignmentOptions.Center, 34);
        }

        private TMP_Text CreateText(string text, int fontSize, TextAlignmentOptions alignment, float height)
        {
            GameObject obj = new GameObject(text.Replace(" ", "") + "Text", typeof(RectTransform));
            obj.transform.SetParent(_panelRoot.transform, false);

            TMP_Text tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.font = ResolveFontAsset();
            tmp.color = Color.white;
            tmp.alignment = alignment;
            tmp.raycastTarget = false;

            LayoutElement layout = obj.AddComponent<LayoutElement>();
            layout.minHeight = height;
            return tmp;
        }

        private void CreateAxisRow(string axis, UnityEngine.Events.UnityAction minusAction, UnityEngine.Events.UnityAction plusAction)
        {
            CreateButtonRow(
                (axis + "-", minusAction),
                (axis + "+", plusAction));
        }

        private void CreateButtonRow(params (string label, UnityEngine.Events.UnityAction action)[] buttons)
        {
            GameObject row = new GameObject("ButtonRow", typeof(RectTransform));
            row.transform.SetParent(_panelRoot.transform, false);

            HorizontalLayoutGroup layout = row.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = true;

            LayoutElement rowLayout = row.AddComponent<LayoutElement>();
            rowLayout.minHeight = 52f;

            foreach ((string label, UnityEngine.Events.UnityAction action) in buttons)
            {
                Button button = CreateButton(row.transform, label);
                button.onClick.AddListener(action);
            }
        }

        private Button CreateButton(Transform parent, string label)
        {
            GameObject obj = new GameObject(label + "Button", typeof(RectTransform));
            obj.transform.SetParent(parent, false);

            Image image = obj.AddComponent<Image>();
            image.color = new Color(0.08f, 0.34f, 0.46f, 0.98f);

            Button button = obj.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(0.12f, 0.48f, 0.64f, 1f);
            colors.pressedColor = new Color(0.05f, 0.24f, 0.34f, 1f);
            button.colors = colors;
            Navigation navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;

            LayoutElement layout = obj.AddComponent<LayoutElement>();
            layout.minWidth = 84f;
            layout.minHeight = 48f;
            layout.flexibleWidth = 1f;

            GameObject labelObj = new GameObject("Label", typeof(RectTransform));
            labelObj.transform.SetParent(obj.transform, false);
            RectTransform labelRect = labelObj.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            TMP_Text tmp = labelObj.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = 19;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 12;
            tmp.fontSizeMax = 19;
            tmp.font = ResolveFontAsset();
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;

            return button;
        }

        private void RefreshMarkerList()
        {
            _markerIds.Clear();

            if (!_registeredFromCoordinator && ArUcoTrackingAppCoordinator.Instance != null)
            {
                _registeredFromCoordinator = true;
                _settings.RegisterMarkersFromCoordinator(ArUcoTrackingAppCoordinator.Instance);
            }

            if (_settings != null)
            {
                foreach (TrackingDebugSettings.ObjectSettings setting in _settings.PerObjectSettings)
                {
                    if (!_markerIds.Contains(setting.markerId))
                    {
                        _markerIds.Add(setting.markerId);
                    }
                }
            }

            _markerIds.Sort();
            if (_selectedMarkerIndex >= _markerIds.Count)
            {
                _selectedMarkerIndex = Mathf.Max(0, _markerIds.Count - 1);
            }
        }

        private void SelectPreviousMarker()
        {
            RefreshMarkerList();
            if (_markerIds.Count == 0)
            {
                SetStatus("マーカー未登録");
                return;
            }

            _selectedMarkerIndex = (_selectedMarkerIndex - 1 + _markerIds.Count) % _markerIds.Count;
            RefreshLabels();
        }

        private void SelectNextMarker()
        {
            RefreshMarkerList();
            if (_markerIds.Count == 0)
            {
                SetStatus("マーカー未登録");
                return;
            }

            _selectedMarkerIndex = (_selectedMarkerIndex + 1) % _markerIds.Count;
            RefreshLabels();
        }

        private void CycleStep()
        {
            _positionStepIndex = (_positionStepIndex + 1) % PositionSteps.Length;
            _rotationStepIndex = (_rotationStepIndex + 1) % RotationSteps.Length;
            RefreshLabels();
        }

        private void AdjustPosition(Vector3 direction)
        {
            int markerId = GetSelectedMarkerId();
            if (markerId < 0 || _settings == null)
            {
                SetStatus("マーカー未選択");
                return;
            }

            TrackingDebugSettings.ObjectSettings setting = _settings.GetOrCreateSettingsForMarker(markerId);
            Vector3 offset = setting.positionOffset + direction * PositionSteps[_positionStepIndex];
            _settings.SetPositionOffset(markerId, offset);
            SetStatus($"Marker {markerId} 位置を調整");
            RefreshLabels();
        }

        private void AdjustRotation(Vector3 axis)
        {
            if (OffsetCalibration.Instance == null)
            {
                SetStatus("OffsetCalibration がありません");
                return;
            }

            OffsetCalibration.Instance.RotationOffset += axis * RotationSteps[_rotationStepIndex];
            SetStatus("全体回転を調整");
            RefreshLabels();
        }

        private void ZeroSelectedMarker()
        {
            int markerId = GetSelectedMarkerId();
            if (markerId >= 0 && _settings != null)
            {
                _settings.SetPositionOffset(markerId, Vector3.zero);
                SetStatus($"Marker {markerId} をリセット");
            }
            RefreshLabels();
        }

        private void ZeroAllOffsets()
        {
            if (_settings != null)
            {
                _settings.ResetAllPositionOffsets();
            }

            if (OffsetCalibration.Instance != null)
            {
                OffsetCalibration.Instance.ResetToZero();
            }

            SetStatus("全オフセットをリセット");
            RefreshLabels();
        }

        private void LogOffsets()
        {
            if (_settings != null)
            {
                _settings.LogCurrentSettings();
            }

            if (OffsetCalibration.Instance != null)
            {
                OffsetCalibration.Instance.LogCurrentOffsets();
            }

            SetStatus("現在値をログに出力しました");
        }

        private int GetSelectedMarkerId()
        {
            RefreshMarkerList();
            if (_markerIds.Count == 0)
            {
                return -1;
            }

            _selectedMarkerIndex = Mathf.Clamp(_selectedMarkerIndex, 0, _markerIds.Count - 1);
            return _markerIds[_selectedMarkerIndex];
        }

        private void RefreshLabels()
        {
            if (_panelRoot == null)
            {
                return;
            }

            int markerId = GetSelectedMarkerId();
            Vector3 positionOffset = Vector3.zero;
            if (markerId >= 0 && _settings != null)
            {
                TrackingDebugSettings.ObjectSettings setting = _settings.GetOrCreateSettingsForMarker(markerId);
                positionOffset = setting.positionOffset;
            }

            Vector3 rotationOffset = OffsetCalibration.Instance != null
                ? OffsetCalibration.Instance.RotationOffset
                : Vector3.zero;

            if (_markerText != null)
            {
                _markerText.text = markerId >= 0 ? $"マーカー: {markerId}" : "マーカー: なし";
            }

            if (_stepText != null)
            {
                _stepText.text = $"調整幅: {PositionSteps[_positionStepIndex]:0.###} m / {RotationSteps[_rotationStepIndex]:0.#} 度";
            }

            if (_posText != null)
            {
                _posText.text = $"Pos X:{positionOffset.x:+0.000;-0.000;0.000} Y:{positionOffset.y:+0.000;-0.000;0.000} Z:{positionOffset.z:+0.000;-0.000;0.000} m";
            }

            if (_rotText != null)
            {
                _rotText.text = $"Rot X:{rotationOffset.x:+0.0;-0.0;0.0} Y:{rotationOffset.y:+0.0;-0.0;0.0} Z:{rotationOffset.z:+0.0;-0.0;0.0} deg";
            }
        }

        private void SetStatus(string message)
        {
            if (_statusText != null)
            {
                _statusText.text = message;
            }
        }

        private void ToggleVisible()
        {
            if (_panelRoot != null)
            {
                SetVisible(!_panelRoot.activeSelf);
            }
        }

        private void SetVisible(bool visible)
        {
            if (_panelRoot != null)
            {
                _panelRoot.SetActive(visible);
                if (visible)
                {
                    RefreshLabels();
                }
            }
        }

        private void EnsureEventSystem()
        {
            EventSystem eventSystem = FindFirstObjectByType<EventSystem>();
            if (eventSystem == null)
            {
                GameObject eventSystemObject = new GameObject("EventSystem");
                eventSystem = eventSystemObject.AddComponent<EventSystem>();
            }

            if (!_preferMetaPointableInput)
            {
                InputSystemUIInputModule inputSystemModule = eventSystem.GetComponent<InputSystemUIInputModule>();
                if (inputSystemModule == null)
                {
                    inputSystemModule = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
                    inputSystemModule.AssignDefaultActions();
                }

                inputSystemModule.enabled = true;
                if (eventSystem.GetComponent<StandaloneInputModule>() == null)
                {
                    eventSystem.gameObject.AddComponent<StandaloneInputModule>();
                }
                return;
            }

            PointableCanvasModule pointableCanvasModule = eventSystem.GetComponent<PointableCanvasModule>();
            if (pointableCanvasModule == null)
            {
                pointableCanvasModule = eventSystem.gameObject.AddComponent<PointableCanvasModule>();
            }

            pointableCanvasModule.enabled = true;
            pointableCanvasModule.ExclusiveMode = false;

            foreach (BaseInputModule inputModule in eventSystem.GetComponents<BaseInputModule>())
            {
                if (inputModule != null && inputModule != pointableCanvasModule)
                {
                    inputModule.enabled = false;
                }
            }
        }

        private TMP_FontAsset ResolveFontAsset()
        {
            if (_fontAsset != null)
            {
                return _fontAsset;
            }

            _fontAsset = Resources.Load<TMP_FontAsset>(_fontResourcePath);
            if (_fontAsset == null)
            {
                Debug.LogWarning($"[RuntimeOffsetAdjustmentPanel] TMP font asset not found at Resources/{_fontResourcePath}.");
            }

            return _fontAsset;
        }

        private static Camera ResolveEventCamera()
        {
            Camera camera = Camera.main;
            if (camera != null)
            {
                return camera;
            }

            return FindFirstObjectByType<Camera>();
        }

        private static void EnsureOffsetCalibration()
        {
            if (OffsetCalibration.Instance != null)
            {
                return;
            }

            GameObject calibrationObject = new GameObject("OffsetCalibration");
            calibrationObject.AddComponent<OffsetCalibration>();
        }
    }
}
