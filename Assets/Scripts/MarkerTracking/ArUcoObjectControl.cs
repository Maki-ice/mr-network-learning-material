using UnityEngine;

namespace TryAR.MarkerTracking
{
    /// <summary>
    /// マーカーと手の距離に基づいて位置更新の許可/不許可を管理するクラス
    /// </summary>
    public class ArUcoObjectControl : MonoBehaviour
    {
        #region Serialized Fields
        
        [Header("Hand References")]
        [Tooltip("左手のTransform（OVRLeftHandVisualなどをドラッグ）")]
        [SerializeField] private Transform _leftHandTransform;
        
        [Tooltip("右手のTransform（OVRRightHandVisualなどをドラッグ）")]
        [SerializeField] private Transform _rightHandTransform;
        
        [Header("Hand Distance Detection")]
        [Tooltip("マーカーと手の距離がこの値以下の場合、トラッキングを再開（メートル）")]
        [SerializeField] private float _handDistanceThreshold = 0.15f;
        
        [Header("Debug")]
        [SerializeField] private bool _enableDebugLog = false;

        [Header("Status (Read Only)")]
        [SerializeField] private bool _isHandNearby;
        [SerializeField] private bool _hasInitialized;
        [SerializeField] private float _closestHandDistance = float.MaxValue;
        
        #endregion

        #region Public Properties
        
        /// <summary>
        /// 位置更新が許可されているかどうか
        /// </summary>
        public bool CanUpdatePosition => !_hasInitialized || _isHandNearby;

        /// <summary>
        /// トラッキングがロックされているかどうか
        /// </summary>
        public bool IsTrackingLocked => _hasInitialized && !_isHandNearby;
        
        /// <summary>
        /// 閾値の取得・設定
        /// </summary>
        public float HandDistanceThreshold
        {
            get => _handDistanceThreshold;
            set => _handDistanceThreshold = Mathf.Max(0f, value);
        }
        
        #endregion

        #region Unity Lifecycle
        
        private void Start()
        {
            // Ensure hands are active for visualization and interaction logic
            if (_leftHandTransform != null) _leftHandTransform.gameObject.SetActive(true);
            if (_rightHandTransform != null) _rightHandTransform.gameObject.SetActive(true);
        }

        private void Update()
        {
            UpdateHandProximity();
        }
        
        #endregion

        #region Private Methods
        
        private void UpdateHandProximity()
        {
            float minDistance = float.MaxValue;
            Vector3 markerPos = transform.position;
            
            // 左手との距離
            if (_leftHandTransform != null && _leftHandTransform.gameObject.activeInHierarchy)
            {
                float dist = Vector3.Distance(markerPos, _leftHandTransform.position);
                if (dist < minDistance) minDistance = dist;
            }
            
            // 右手との距離
            if (_rightHandTransform != null && _rightHandTransform.gameObject.activeInHierarchy)
            {
                float dist = Vector3.Distance(markerPos, _rightHandTransform.position);
                if (dist < minDistance) minDistance = dist;
            }
            
            _closestHandDistance = minDistance;
            
            // 状態更新
            bool wasNearby = _isHandNearby;
            _isHandNearby = (minDistance <= _handDistanceThreshold);
            
            // 状態変化時のログ
            if (_enableDebugLog && _isHandNearby != wasNearby)
            {
                string state = _isHandNearby ? "Tracking unlocked" : "Tracking locked";
                Debug.Log($"[ArUcoObjectControl] {gameObject.name}: {state} (dist={minDistance:F3}m)");
            }
        }
        
        #endregion

        #region Public Methods
        
        /// <summary>
        /// 初期化状態をリセット（次のマーカー検出で再配置される）
        /// </summary>
        public void ResetInitialization()
        {
            _hasInitialized = false;
            _isHandNearby = false;
        }

        /// <summary>
        /// 配置完了としてマーク（位置をロック）
        /// </summary>
        public void MarkAsInitialized()
        {
            if (!_hasInitialized)
            {
                _hasInitialized = true;
                if (_enableDebugLog)
                    Debug.Log($"[ArUcoObjectControl] {gameObject.name}: Position locked.");
            }
        }

        /// <summary>
        /// トラッキングを手動でアンロック
        /// </summary>
        public void UnlockTracking()
        {
            _hasInitialized = false;
            if (_enableDebugLog)
                Debug.Log($"[ArUcoObjectControl] {gameObject.name}: Tracking unlocked.");
        }
        
        #endregion
    }
}

