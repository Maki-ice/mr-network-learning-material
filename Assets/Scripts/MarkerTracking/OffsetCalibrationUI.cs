using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TryAR.MarkerTracking
{
    /// <summary>
    /// OffsetCalibrationのデバッグUI。
    /// VR空間でスライダーを操作して位置・回転オフセットを調整可能。
    /// </summary>
    public class OffsetCalibrationUI : MonoBehaviour
    {
        #region Serialized Fields
        [Header("Position Sliders")]
        [SerializeField] private Slider _posXSlider;
        [SerializeField] private Slider _posYSlider;
        [SerializeField] private Slider _posZSlider;

        [Header("Rotation Sliders")]
        [SerializeField] private Slider _rotXSlider;
        [SerializeField] private Slider _rotYSlider;
        [SerializeField] private Slider _rotZSlider;

        [Header("Value Labels")]
        [SerializeField] private TMP_Text _posXLabel;
        [SerializeField] private TMP_Text _posYLabel;
        [SerializeField] private TMP_Text _posZLabel;
        [SerializeField] private TMP_Text _rotXLabel;
        [SerializeField] private TMP_Text _rotYLabel;
        [SerializeField] private TMP_Text _rotZLabel;

        [Header("Buttons")]
        [SerializeField] private Button _saveButton;
        [SerializeField] private Button _resetButton;

        [Header("Settings")]
        [Tooltip("位置オフセットの最大値 (メートル)")]
        [SerializeField] private float _positionRange = 0.1f;
        [Tooltip("回転オフセットの最大値 (度)")]
        [SerializeField] private float _rotationRange = 30f;

        [Header("Toggle Settings")]
        [Tooltip("UIを表示/非表示するためのトグルオブジェクト（オプション）")]
        [SerializeField] private GameObject _uiPanel;
        [SerializeField] private bool _startHidden = true;
        #endregion

        #region Private Fields
        private bool _isInitialized = false;
        #endregion

        #region Unity Lifecycle
        private void OnEnable()
        {
            if (OffsetCalibration.Instance != null)
            {
                OffsetCalibration.Instance.OnOffsetChanged += RefreshUI;
            }
        }

        private void OnDisable()
        {
            if (OffsetCalibration.Instance != null)
            {
                OffsetCalibration.Instance.OnOffsetChanged -= RefreshUI;
            }
        }

        private void Start()
        {
            InitializeUI();

            if (_startHidden && _uiPanel != null)
            {
                _uiPanel.SetActive(false);
            }
        }
        #endregion

        #region Initialization
        private void InitializeUI()
        {
            // スライダーの範囲を設定
            SetSliderRange(_posXSlider, -_positionRange, _positionRange);
            SetSliderRange(_posYSlider, -_positionRange, _positionRange);
            SetSliderRange(_posZSlider, -_positionRange, _positionRange);
            SetSliderRange(_rotXSlider, -_rotationRange, _rotationRange);
            SetSliderRange(_rotYSlider, -_rotationRange, _rotationRange);
            SetSliderRange(_rotZSlider, -_rotationRange, _rotationRange);

            // リスナーを登録
            if (_posXSlider != null) _posXSlider.onValueChanged.AddListener(OnPosXChanged);
            if (_posYSlider != null) _posYSlider.onValueChanged.AddListener(OnPosYChanged);
            if (_posZSlider != null) _posZSlider.onValueChanged.AddListener(OnPosZChanged);
            if (_rotXSlider != null) _rotXSlider.onValueChanged.AddListener(OnRotXChanged);
            if (_rotYSlider != null) _rotYSlider.onValueChanged.AddListener(OnRotYChanged);
            if (_rotZSlider != null) _rotZSlider.onValueChanged.AddListener(OnRotZChanged);

            // ボタンのOnClickイベントはUnity EditorのInspectorから設定してください

            _isInitialized = true;

            // 初期値を反映
            RefreshUI();
        }

        private void SetSliderRange(Slider slider, float min, float max)
        {
            if (slider != null)
            {
                slider.minValue = min;
                slider.maxValue = max;
            }
        }
        #endregion

        #region UI Event Handlers
        private void OnPosXChanged(float value)
        {
            if (!_isInitialized || OffsetCalibration.Instance == null) return;
            OffsetCalibration.Instance.PositionX = value;
            UpdateLabel(_posXLabel, "X", value, "m");
        }

        private void OnPosYChanged(float value)
        {
            if (!_isInitialized || OffsetCalibration.Instance == null) return;
            OffsetCalibration.Instance.PositionY = value;
            UpdateLabel(_posYLabel, "Y", value, "m");
        }

        private void OnPosZChanged(float value)
        {
            if (!_isInitialized || OffsetCalibration.Instance == null) return;
            OffsetCalibration.Instance.PositionZ = value;
            UpdateLabel(_posZLabel, "Z", value, "m");
        }

        private void OnRotXChanged(float value)
        {
            if (!_isInitialized || OffsetCalibration.Instance == null) return;
            OffsetCalibration.Instance.RotationX = value;
            UpdateLabel(_rotXLabel, "RX", value, "°");
        }

        private void OnRotYChanged(float value)
        {
            if (!_isInitialized || OffsetCalibration.Instance == null) return;
            OffsetCalibration.Instance.RotationY = value;
            UpdateLabel(_rotYLabel, "RY", value, "°");
        }

        private void OnRotZChanged(float value)
        {
            if (!_isInitialized || OffsetCalibration.Instance == null) return;
            OffsetCalibration.Instance.RotationZ = value;
            UpdateLabel(_rotZLabel, "RZ", value, "°");
        }

        public void OnSaveButtonClicked()
        {
            // 永続保存は行わず、現在値を Inspector 転記用にログ出力する。
            if (OffsetCalibration.Instance != null)
            {
                OffsetCalibration.Instance.LogCurrentOffsets();
                Debug.Log("[OffsetCalibrationUI] Current offsets logged. Copy them into the Inspector.");
            }
        }

        public void OnResetButtonClicked()
        {
            if (OffsetCalibration.Instance != null)
            {
                OffsetCalibration.Instance.ResetToZero();
                RefreshUI();
                Debug.Log("[OffsetCalibrationUI] Settings reset to zero.");
            }
        }
        #endregion

        #region UI Refresh
        /// <summary>
        /// OffsetCalibrationの現在値をUIに反映
        /// </summary>
        public void RefreshUI()
        {
            if (OffsetCalibration.Instance == null) return;

            var offset = OffsetCalibration.Instance;

            // スライダーの値を更新（リスナーをトリガーしないように一時的に無効化）
            SetSliderValueWithoutNotify(_posXSlider, offset.PositionX);
            SetSliderValueWithoutNotify(_posYSlider, offset.PositionY);
            SetSliderValueWithoutNotify(_posZSlider, offset.PositionZ);
            SetSliderValueWithoutNotify(_rotXSlider, offset.RotationX);
            SetSliderValueWithoutNotify(_rotYSlider, offset.RotationY);
            SetSliderValueWithoutNotify(_rotZSlider, offset.RotationZ);

            // ラベルを更新
            UpdateLabel(_posXLabel, "X", offset.PositionX, "m");
            UpdateLabel(_posYLabel, "Y", offset.PositionY, "m");
            UpdateLabel(_posZLabel, "Z", offset.PositionZ, "m");
            UpdateLabel(_rotXLabel, "RX", offset.RotationX, "°");
            UpdateLabel(_rotYLabel, "RY", offset.RotationY, "°");
            UpdateLabel(_rotZLabel, "RZ", offset.RotationZ, "°");
        }

        private void SetSliderValueWithoutNotify(Slider slider, float value)
        {
            if (slider != null)
            {
                slider.SetValueWithoutNotify(value);
            }
        }

        private void UpdateLabel(TMP_Text label, string prefix, float value, string unit)
        {
            if (label != null)
            {
                label.text = $"{prefix}: {value:F3}{unit}";
            }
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
                if (newState) RefreshUI();
            }
        }
        #endregion
    }
}
