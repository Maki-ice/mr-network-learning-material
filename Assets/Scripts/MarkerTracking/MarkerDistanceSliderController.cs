using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

namespace TryAR.MarkerTracking
{
    /// <summary>
    /// スライダーでMarkerDistanceThresholdを調整するコントローラー
    /// 複数のArUcoMarkerDistanceControlに一括で値を適用可能
    /// </summary>
    public class MarkerDistanceSliderController : MonoBehaviour
    {
        [Header("UI References")]
        [Tooltip("距離閾値を変更するスライダー")]
        [SerializeField] private Slider _distanceSlider;
        
        [Tooltip("現在の値を表示するテキスト（オプション）")]
        [SerializeField] private TMP_Text _valueText;
        
        [Header("Slider Settings")]
        [Tooltip("スライダーの最小値（メートル）")]
        [SerializeField] private float _minValue = 0.05f;
        
        [Tooltip("スライダーの最大値（メートル）")]
        [SerializeField] private float _maxValue = 1.0f;
        
        [Tooltip("初期値（メートル）")]
        [SerializeField] private float _defaultValue = 0.5f;
        
        [Header("Target Controls")]
        [Tooltip("閾値を変更する対象。空の場合はシーン内の全てのArUcoMarkerDistanceControlを検索")]
        [SerializeField] private List<ArUcoMarkerDistanceControl> _targetControls = new List<ArUcoMarkerDistanceControl>();
        
        [Tooltip("シーン内の全てのArUcoMarkerDistanceControlを自動検索するか")]
        [SerializeField] private bool _autoFindControls = true;

        private void Start()
        {
            // 自動検索が有効で、対象が空の場合はシーン内を検索
            if (_autoFindControls && _targetControls.Count == 0)
            {
                FindAllControls();
            }
            
            // スライダーの設定
            if (_distanceSlider != null)
            {
                _distanceSlider.minValue = _minValue;
                _distanceSlider.maxValue = _maxValue;
                _distanceSlider.value = _defaultValue;
                
                // リスナーを追加
                _distanceSlider.onValueChanged.AddListener(OnSliderValueChanged);
                
                // 初期値を適用
                ApplyThresholdToAll(_defaultValue);
                UpdateValueText(_defaultValue);
            }
            else
            {
                Debug.LogWarning("[MarkerDistanceSliderController] Slider is not assigned!");
            }
        }

        private void OnDestroy()
        {
            // リスナーを削除
            if (_distanceSlider != null)
            {
                _distanceSlider.onValueChanged.RemoveListener(OnSliderValueChanged);
            }
        }

        /// <summary>
        /// シーン内の全てのArUcoMarkerDistanceControlを検索
        /// </summary>
        public void FindAllControls()
        {
            _targetControls.Clear();
            var controls = FindObjectsOfType<ArUcoMarkerDistanceControl>();
            _targetControls.AddRange(controls);
            Debug.Log($"[MarkerDistanceSliderController] Found {controls.Length} ArUcoMarkerDistanceControl components");
        }

        /// <summary>
        /// スライダーの値が変更された時の処理
        /// </summary>
        private void OnSliderValueChanged(float value)
        {
            ApplyThresholdToAll(value);
            UpdateValueText(value);
        }

        /// <summary>
        /// 全ての対象に閾値を適用
        /// </summary>
        private void ApplyThresholdToAll(float threshold)
        {
            foreach (var control in _targetControls)
            {
                if (control != null)
                {
                    control.MarkerDistanceThreshold = threshold;
                }
            }
        }

        /// <summary>
        /// 値表示テキストを更新
        /// </summary>
        private void UpdateValueText(float value)
        {
            if (_valueText != null)
            {
                _valueText.text = $"{value:F2}m";
            }
        }

        /// <summary>
        /// 現在のスライダー値を取得
        /// </summary>
        public float CurrentValue => _distanceSlider != null ? _distanceSlider.value : _defaultValue;

        /// <summary>
        /// スライダーの値をプログラムから設定
        /// </summary>
        public void SetValue(float value)
        {
            if (_distanceSlider != null)
            {
                _distanceSlider.value = Mathf.Clamp(value, _minValue, _maxValue);
            }
        }
    }
}
