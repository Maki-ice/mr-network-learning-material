using UnityEngine;

namespace TryAR.MarkerTracking
{
    /// <summary>
    /// マーカーと手の距離に基づいて位置更新の許可/不許可を管理するクラス
    /// 手がマーカーに近い場合にトラッキングを許可する
    /// </summary>
    public class ArUcoMarkerDistanceControl : MonoBehaviour
    {
        #region Serialized Fields
        
        [Header("Hand References")]
        [Tooltip("左手のTransform（OVRLeftHandVisualなどをドラッグ）")]
        [SerializeField] private Transform _leftHandTransform;
        
        [Tooltip("右手のTransform（OVRRightHandVisualなどをドラッグ）")]
        [SerializeField] private Transform _rightHandTransform;
        
        [Header("Hand-Object Distance Detection")]
        [Tooltip("Tracking is unlocked when either hand is within this distance of the virtual object, not the marker.")]
        [SerializeField] private float _markerDistanceThreshold = 0.5f;
        
        [Header("Force Reset Settings")]
        [Tooltip("オブジェクトとマーカーの距離がこの値を超えた場合、強制的にマーカー位置にリセット（メートル）。0で無効化")]
        [SerializeField] private float _forceResetDistance = 0.5f;
        [Tooltip("Keep following the marker after the first pose update. Enable this for physical proxy objects that should move with their printed marker.")]
        [SerializeField] private bool _allowContinuousMarkerTracking = false;
        [Tooltip("Allow marker pose outliers to unlock an already locked object. Keep disabled in exercise scenes unless the physical marker is intentionally moved.")]
        [SerializeField] private bool _enableAutomaticForceReset = false;
        
        [Header("Debug")]
        [SerializeField] private bool _enableDebugLog = false;

        [Header("Status (Read Only)")]
        [SerializeField] private bool _isHandNearMarker;
        [SerializeField] private bool _hasInitialized;
        [SerializeField] private float _lastHandToMarkerDistance = float.MaxValue;
        [SerializeField] private float _lastObjectToMarkerDistance = float.MaxValue;
        [SerializeField] private Vector3 _lastDetectedMarkerPosition;
        [SerializeField] private bool _forceResetTriggered;
        [SerializeField] private float _initialMarkerDistance = -1f; // Initial distance including offset
        
        #endregion

        #region Public Properties
        
        /// <summary>
        /// 位置更新が許可されているかどうか
        /// 未初期化の場合、手がマーカーに近い場合、または強制リセット時に許可
        /// </summary>
        public bool CanUpdatePosition => _allowContinuousMarkerTracking || !_hasInitialized || _isHandNearMarker || (_enableAutomaticForceReset && _forceResetTriggered);

        /// <summary>
        /// トラッキングがロックされているかどうか
        /// </summary>
        public bool IsTrackingLocked => !_allowContinuousMarkerTracking && _hasInitialized && !_isHandNearMarker && !(_enableAutomaticForceReset && _forceResetTriggered);
        public bool IsHandNearObject => _isHandNearMarker;
        
        /// <summary>
        /// マーカー距離閾値の取得・設定
        /// </summary>
        public float MarkerDistanceThreshold
        {
            get => _markerDistanceThreshold;
            set => _markerDistanceThreshold = Mathf.Max(0f, value);
        }

        public float HandObjectDistanceThreshold
        {
            get => MarkerDistanceThreshold;
            set => MarkerDistanceThreshold = value;
        }

        /// <summary>
        /// 強制リセット距離の取得・設定
        /// </summary>
        public float ForceResetDistance
        {
            get => _forceResetDistance;
            set => _forceResetDistance = Mathf.Max(0f, value);
        }

        public bool EnableAutomaticForceReset
        {
            get => _enableAutomaticForceReset;
            set => _enableAutomaticForceReset = value;
        }

        public bool AllowContinuousMarkerTracking
        {
            get => _allowContinuousMarkerTracking;
            set => _allowContinuousMarkerTracking = value;
        }

        /// <summary>
        /// 最後に検出されたマーカー位置
        /// </summary>
        public Vector3 LastDetectedMarkerPosition => _lastDetectedMarkerPosition;

        /// <summary>
        /// 最後の手からマーカーまでの距離
        /// </summary>
        public float LastHandToMarkerDistance => _lastHandToMarkerDistance;
        public float LastHandToObjectDistance => _lastHandToMarkerDistance;

        /// <summary>
        /// 強制リセットがトリガーされたかどうか
        /// </summary>
        public bool ForceResetTriggered => _forceResetTriggered;
        
        #endregion

        #region Public Methods
        
        /// <summary>
        /// マーカーが検出された時に呼び出す
        /// 手とマーカーの距離、およびオブジェクトとマーカーの距離を計算
        /// </summary>
        /// <param name="markerWorldPosition">検出されたマーカーのワールド座標</param>
        /// <returns>トラッキングを許可するかどうか</returns>
        public bool UpdateMarkerDetection(Vector3 markerWorldPosition)
        {
            // Sync global threshold from TrackingDebugSettings
            if (TrackingDebugSettings.Instance != null)
            {
                _markerDistanceThreshold = TrackingDebugSettings.Instance.GlobalMarkerDistanceThreshold;
            }
            
            _lastDetectedMarkerPosition = markerWorldPosition;
            _forceResetTriggered = false;
            
            // 手とマーカーの最短距離を計算
            // 変更: 直感的な操作のため、「マーカー」ではなく「このオブジェクト」と手の距離を計測する
            float minHandDistance = float.MaxValue;
            
            if (_leftHandTransform != null && _leftHandTransform.gameObject.activeInHierarchy)
            {
                // Use transform.position (Object position) instead of markerWorldPosition
                float dist = Vector3.Distance(_leftHandTransform.position, transform.position);
                if (dist < minHandDistance) minHandDistance = dist;
            }
            
            if (_rightHandTransform != null && _rightHandTransform.gameObject.activeInHierarchy)
            {
                // Use transform.position (Object position) instead of markerWorldPosition
                float dist = Vector3.Distance(_rightHandTransform.position, transform.position);
                if (dist < minHandDistance) minHandDistance = dist;
            }
            
            _lastHandToMarkerDistance = minHandDistance;
            
            // Debug: Check why hand is not detected
            if (_enableDebugLog && Time.frameCount % 60 == 0) // Log every ~1 second (assuming 60fps)
            {
                string handStatus = "Not Found/Inactive";
                if (_leftHandTransform != null && _leftHandTransform.gameObject.activeInHierarchy) handStatus = "L:Active";
                else if (_leftHandTransform != null) handStatus = "L:Inactive";
                
                if (_rightHandTransform != null && _rightHandTransform.gameObject.activeInHierarchy) handStatus += ", R:Active";
                else if (_rightHandTransform != null) handStatus += ", R:Inactive";
                
                Debug.Log($"[ArUcoMarkerDistanceControl] {gameObject.name} Hand Check: Status=[{handStatus}], MinDist(Hand-Obj)={minHandDistance:F3}m, Threshold={_markerDistanceThreshold:F3}m");
            }
            
            // オブジェクトとマーカーの距離を計算
            float objectToMarkerDistance = Vector3.Distance(transform.position, markerWorldPosition);
            _lastObjectToMarkerDistance = objectToMarkerDistance;
            
            // 強制リセット判定（オブジェクトが予期せぬ位置に移動した場合）
            // オフセットを考慮するため、初期化時の距離からの偏差を見る
            if (_enableAutomaticForceReset && _forceResetDistance > 0 && _hasInitialized)
            {
                // 初期距離が未設定の場合は現在の距離を使用（安全策）
                float targetDistance = _initialMarkerDistance >= 0 ? _initialMarkerDistance : objectToMarkerDistance;
                float deviation = Mathf.Abs(objectToMarkerDistance - targetDistance);

                if (deviation > _forceResetDistance)
                {
                    _forceResetTriggered = true;
                    if (_enableDebugLog)
                    {
                        Debug.Log($"[ArUcoMarkerDistanceControl] {gameObject.name}: Force reset triggered! " +
                                  $"Deviation={deviation:F3}m > threshold={_forceResetDistance:F3}m " +
                                  $"(Current Dist={objectToMarkerDistance:F3}m, Initial Dist={targetDistance:F3}m)");
                    }
                }
            }
            
            // 手とマーカーの距離で状態更新
            bool wasNearMarker = _isHandNearMarker;
            _isHandNearMarker = (minHandDistance <= _markerDistanceThreshold);
            
            // 状態変化時のログ
            if (_enableDebugLog && _isHandNearMarker != wasNearMarker)
            {
                string state = _isHandNearMarker ? "Tracking unlocked (hand near object)" : "Tracking locked (hand far from object)";
                Debug.Log($"[ArUcoMarkerDistanceControl] {gameObject.name}: {state} " +
                          $"(hand-object dist={minHandDistance:F3}m, threshold={_markerDistanceThreshold:F3}m)");
            }
            
            // 詳細デバッグ: トラッキングが許可された理由を表示
            if (_enableDebugLog && CanUpdatePosition && Time.frameCount % 60 == 0)
            {
                string reason = "";
                if (_allowContinuousMarkerTracking) reason = "continuous marker tracking";
                else if (!_hasInitialized) reason = "未初期化";
                else if (_isHandNearMarker) reason = $"手がオブジェクト近くにある (dist={minHandDistance:F3}m <= threshold={_markerDistanceThreshold:F3}m)";
                else if (_enableAutomaticForceReset && _forceResetTriggered) reason = $"強制リセット (deviation > {_forceResetDistance:F3}m)";
                
                Debug.Log($"[ArUcoMarkerDistanceControl] {gameObject.name}: トラッキング許可 - 理由: {reason}");
            }
            
            return CanUpdatePosition;
        }

        /// <summary>
        /// 初期化状態をリセット（次のマーカー検出で再配置される）
        /// </summary>
        public void ResetInitialization()
        {
            _hasInitialized = false;
            _isHandNearMarker = false;
            _forceResetTriggered = false;
            _lastHandToMarkerDistance = float.MaxValue;
            _lastObjectToMarkerDistance = float.MaxValue;
            _initialMarkerDistance = -1f;
            
            if (_enableDebugLog)
                Debug.Log($"[ArUcoMarkerDistanceControl] {gameObject.name}: Initialization reset.");
        }

        /// <summary>
        /// 配置完了としてマーク（位置をロック）
        /// </summary>
        public void MarkAsInitialized()
        {
            // 位置が更新された直後に呼ばれるため、現在のマーカーとの距離を「正しい距離（オフセット込み）」として保存
            if (_lastDetectedMarkerPosition != Vector3.zero)
            {
                _initialMarkerDistance = Vector3.Distance(transform.position, _lastDetectedMarkerPosition);
            }
            else
            {
                 // マーカー位置が不明な場合は念のため現在位置との距離（ほぼ0のはずだがオフセット分など）
                 // 本来はUpdateMarkerDetection後に呼ばれるので_lastDetectedMarkerPositionはあるはず
                 _initialMarkerDistance = 0f;
            }

            if (!_hasInitialized)
            {
                _hasInitialized = true;
                _forceResetTriggered = false;
                if (_enableDebugLog)
                    Debug.Log($"[ArUcoMarkerDistanceControl] {gameObject.name}: Position locked. Initial Dist={_initialMarkerDistance:F3}m");
            }
        }

        /// <summary>
        /// トラッキングを手動でアンロック
        /// </summary>
        public void UnlockTracking()
        {
            _hasInitialized = false;
            _forceResetTriggered = false;
            // Unlock時は初期距離もリセットすべきか検討だが、再配置前提ならリセット
            _initialMarkerDistance = -1f;
            
            if (_enableDebugLog)
                Debug.Log($"[ArUcoMarkerDistanceControl] {gameObject.name}: Tracking unlocked manually.");
        }

        /// <summary>
        /// 強制リセットフラグをクリア
        /// </summary>
        public void ClearForceReset()
        {
            _forceResetTriggered = false;
            // ForceReset後に位置が戻ったと仮定して、初期距離を再設定するかは微妙だが、
            // 次のフレームでMarkAsInitializedが呼ばれるはずなのでそこで更新される
        }
        
        #endregion
    }
}
