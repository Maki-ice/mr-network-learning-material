using UnityEngine;

namespace TryAR.MarkerTracking
{
    /// <summary>
    /// Quest のリセンタリング／床面の再推定で MR 空間全体が垂直方向に急にずれる
    /// （空間が「下がる」）問題に対する防御コンポーネント。
    ///
    /// Recenter イベント（<see cref="OVRManager"/> の RecenteredPose）を検知し、
    /// 1) 頭部(CenterEyeAnchor)のワールドYの不連続な飛びを計測して
    ///    <see cref="CameraRigYFixer"/> の固定Y値を相殺方向に補正し、視点の連続性を回復する。
    ///    これによりワールド配置のコンテンツ（ネットワーク機器・UIパネル等）が一括で元の見え方に戻る。
    /// 2) ArUco マーカーの再検出を促し、機器を物理マーカー基準に再整列させる。
    ///
    /// 注意:
    /// - 垂直補正は実機固有の現象を相手にするため、必ず実機で挙動確認してから本番運用すること。
    /// - 想定外の暴走を避けるため、1回あたり/累積ともに補正量をクランプしている。
    /// </summary>
    public class RecenterFloorRecovery : MonoBehaviour
    {
        [Header("References (未設定なら自動解決を試行)")]
        [Tooltip("リグのY固定を担う CameraRigYFixer。垂直補正はこの固定値を介して行う。")]
        [SerializeField] private CameraRigYFixer _cameraRigYFixer;

        [Tooltip("頭部の基準（CenterEyeAnchor）。ワールドYの飛びを計測するために使用。CameraRigYFixer の子孫であること。")]
        [SerializeField] private Transform _headAnchor;

        [Tooltip("マーカー再検出を呼び出す対象。")]
        [SerializeField] private ArUcoTrackingAppCoordinator _trackingCoordinator;

        [Header("Vertical Compensation")]
        [Tooltip("Recenter 時に頭部Yの飛びを相殺して空間の垂直ずれを戻す。")]
        [SerializeField] private bool _compensateVerticalShift = true;

        [Tooltip("これ未満のYの飛びは補正しない（ノイズ/微小な実頭部移動を無視）。メートル。")]
        [SerializeField, Min(0f)] private float _minShiftToCompensate = 0.03f;

        [Tooltip("1回の Recenter で許す最大補正量。メートル。")]
        [SerializeField, Min(0f)] private float _maxCompensationPerEvent = 0.6f;

        [Tooltip("初期固定値からの累積補正の上限。連続 Recenter での暴走を防ぐ。メートル。")]
        [SerializeField, Min(0f)] private float _maxTotalCompensation = 1.0f;

        [Header("Marker Re-Alignment")]
        [Tooltip("Recenter 時にマーカー再検出を再開し、機器を物理マーカー基準に再整列させる。")]
        [SerializeField] private bool _reRunMarkerDetection = true;

        [Header("Debug")]
        [SerializeField] private bool _debugLog = true;

        private float _lastHeadWorldY;
        private bool _hasLastHeadY;
        private bool _recenterPending;
        private bool _subscribed;
        private float _baselineFixedY;
        private bool _hasBaseline;

        private void Awake()
        {
            ResolveReferencesIfNeeded();
        }

        private void OnEnable()
        {
            TrySubscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void TrySubscribe()
        {
            if (_subscribed)
            {
                return;
            }

            // OVRManager.display は OVRManager.Awake 後に生成されるため、null の場合は Update で再試行する。
            if (OVRManager.display != null)
            {
                OVRManager.display.RecenteredPose += HandleRecentered;
                _subscribed = true;
                if (_debugLog)
                {
                    Debug.Log("[RecenterFloorRecovery] Subscribed to RecenteredPose.");
                }
            }
        }

        private void Unsubscribe()
        {
            if (!_subscribed)
            {
                return;
            }

            if (OVRManager.display != null)
            {
                OVRManager.display.RecenteredPose -= HandleRecentered;
            }
            _subscribed = false;
        }

        private void Update()
        {
            if (!_subscribed)
            {
                TrySubscribe();
            }
        }

        private void LateUpdate()
        {
            // Recenter 後の安定した1フレームで補正を適用する。
            if (_recenterPending)
            {
                _recenterPending = false;
                ApplyRecenterRecovery();
            }

            // 直近の頭部ワールドYを記録（次回 Recenter 直前の基準として使用）。
            if (_headAnchor != null)
            {
                _lastHeadWorldY = _headAnchor.position.y;
                _hasLastHeadY = true;
            }
        }

        private void HandleRecentered()
        {
            // RecenteredPose はポーズ適用後に発火する。即時計測せず、次の LateUpdate で
            // 安定したワールドYを使って飛び量を求める。
            _recenterPending = true;
            if (_debugLog)
            {
                Debug.Log("[RecenterFloorRecovery] Recenter detected. Recovery scheduled.");
            }
        }

        private void ApplyRecenterRecovery()
        {
            CompensateVerticalShift();
            ReRunMarkerDetection();
        }

        private void CompensateVerticalShift()
        {
            if (!_compensateVerticalShift)
            {
                return;
            }

            if (_cameraRigYFixer == null || _headAnchor == null || !_hasLastHeadY)
            {
                if (_debugLog)
                {
                    Debug.LogWarning("[RecenterFloorRecovery] Vertical compensation skipped (missing reference or baseline).");
                }
                return;
            }

            if (!_hasBaseline)
            {
                _baselineFixedY = _cameraRigYFixer.FixedYPosition;
                _hasBaseline = true;
            }

            // Recenter 直前(=前フレーム)と直後で、リグの固定Yは同一なので
            // この差分は床再推定による頭部ローカルYの飛びを表す。
            float postHeadWorldY = _headAnchor.position.y;
            float deltaY = postHeadWorldY - _lastHeadWorldY;

            if (Mathf.Abs(deltaY) < _minShiftToCompensate)
            {
                return;
            }

            // 頭部が deltaY 飛んだ分、リグ固定Yを逆向きに動かして視点を連続させる。
            float clampedDelta = Mathf.Clamp(deltaY, -_maxCompensationPerEvent, _maxCompensationPerEvent);
            float newFixedY = _cameraRigYFixer.FixedYPosition - clampedDelta;

            // 初期基準からの累積補正を制限して暴走を防ぐ。
            newFixedY = Mathf.Clamp(
                newFixedY,
                _baselineFixedY - _maxTotalCompensation,
                _baselineFixedY + _maxTotalCompensation);

            _cameraRigYFixer.SetFixedYPosition(newFixedY);

            if (_debugLog)
            {
                Debug.Log(
                    $"[RecenterFloorRecovery] Vertical shift {deltaY:F3}m detected. " +
                    $"RigFixedY {_cameraRigYFixer.FixedYPosition:F3} (baseline {_baselineFixedY:F3}).");
            }
        }

        private void ReRunMarkerDetection()
        {
            if (!_reRunMarkerDetection || _trackingCoordinator == null)
            {
                return;
            }

            _trackingCoordinator.ResetMarkerDetection();
            if (_debugLog)
            {
                Debug.Log("[RecenterFloorRecovery] Marker detection restarted for re-alignment.");
            }
        }

        private void ResolveReferencesIfNeeded()
        {
            if (_cameraRigYFixer == null)
            {
                _cameraRigYFixer = FindAnyObjectByType<CameraRigYFixer>();
            }

            if (_trackingCoordinator == null)
            {
                _trackingCoordinator = FindAnyObjectByType<ArUcoTrackingAppCoordinator>();
            }

            // _headAnchor は CameraRigYFixer の子孫から CenterEyeAnchor を探す。
            if (_headAnchor == null && _cameraRigYFixer != null)
            {
                _headAnchor = FindChildByName(_cameraRigYFixer.transform, "CenterEyeAnchor");
            }

            // 見つからなければシーン全体から CenterEyeAnchor を探すフォールバック。
            if (_headAnchor == null)
            {
                _headAnchor = FindSceneTransformByName("CenterEyeAnchor");
            }

            if (_debugLog && _headAnchor == null)
            {
                Debug.LogWarning("[RecenterFloorRecovery] _headAnchor 未解決。垂直補正には CenterEyeAnchor の割り当てが必要。");
            }
        }

        private static Transform FindSceneTransformByName(string targetName)
        {
            GameObject[] objects = Resources.FindObjectsOfTypeAll<GameObject>();
            foreach (GameObject candidate in objects)
            {
                if (candidate != null &&
                    candidate.name == targetName &&
                    candidate.scene.IsValid())
                {
                    return candidate.transform;
                }
            }

            return null;
        }

        private static Transform FindChildByName(Transform root, string targetName)
        {
            if (root == null)
            {
                return null;
            }

            Transform[] children = root.GetComponentsInChildren<Transform>(true);
            foreach (Transform child in children)
            {
                if (child.name == targetName)
                {
                    return child;
                }
            }

            return null;
        }
    }
}
