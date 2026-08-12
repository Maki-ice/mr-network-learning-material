using UnityEngine;
using System;
using System.Collections.Generic;
using System.Text;

namespace TryAR.MarkerTracking
{
    /// <summary>
    /// ランタイムでマーカートラッキングパラメータを調整可能にするシングルトン。
    /// 各マーカーID別のオフセット/スケール、およびグローバルなMarkerDistanceThresholdを管理。
    /// 値の「正本」は Inspector の SerializeField。実機ではランタイムで一時的に調整して
    /// 良い値を探り、その値を <see cref="LogCurrentSettings"/> でログに出力する。
    /// ログに残した値を Unity の Inspector に書き写すことで設定を確定させる運用。
    /// （PlayerPrefs などの永続ストレージには保存しない。）
    /// </summary>
    public class TrackingDebugSettings : MonoBehaviour
    {
        #region Singleton
        private static TrackingDebugSettings _instance;
        public static TrackingDebugSettings Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindAnyObjectByType<TrackingDebugSettings>();
                }
                return _instance;
            }
        }
        #endregion

        #region Nested Types
        /// <summary>
        /// マーカーID別のオブジェクト設定
        /// </summary>
        [Serializable]
        public class ObjectSettings
        {
            public int markerId;
            public Vector3 positionOffset = Vector3.zero;
            public Vector3 rotationOffset = Vector3.zero;
            public float scale = 1.0f;

            public ObjectSettings(int id)
            {
                markerId = id;
            }

            public ObjectSettings Clone()
            {
                return new ObjectSettings(markerId)
                {
                    positionOffset = positionOffset,
                    rotationOffset = rotationOffset,
                    scale = scale
                };
            }
        }
        #endregion

        #region Legacy PlayerPrefs Keys (cleanup only)
        // 旧実装で使用していたキー。Awakeで掃除するためだけに残している。
        private const string LEGACY_KEY_PREFIX = "TrackingDebug_";
        private const string LEGACY_KEY_GLOBAL_THRESHOLD = LEGACY_KEY_PREFIX + "GlobalThreshold";
        private const string LEGACY_KEY_OBJECT_COUNT = LEGACY_KEY_PREFIX + "ObjectCount";
        private const float DEFAULT_HAND_OBJECT_DISTANCE_THRESHOLD = 0.3f;
        #endregion

        #region Serialized Fields
        [Header("Global Settings")]
        [Tooltip("Hand-to-virtual-object distance threshold in meters. This does not use the marker position.")]
        [SerializeField] private float _globalMarkerDistanceThreshold = DEFAULT_HAND_OBJECT_DISTANCE_THRESHOLD;

        [Header("Per-Object Settings")]
        [Tooltip("マーカーID別の調整パラメータ（正本）。実機で調整→ログ出力→ここに書き写す。")]
        [SerializeField] private List<ObjectSettings> _perObjectSettings = new List<ObjectSettings>();

        [Header("Settings")]
        [Tooltip("起動時にオフセットを強制的にゼロへ（デバッグ用）")]
        [SerializeField] private bool _forceZeroOffsetsOnAwake = false;
        [Tooltip("起動時にランタイム調整パネルを生成する")]
        [SerializeField] private bool _createRuntimeAdjustmentPanelOnAwake = false;
        [Tooltip("起動時に旧バージョンの PlayerPrefs に残った設定を削除する")]
        [SerializeField] private bool _clearLegacyPlayerPrefsOnAwake = true;

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLog = false;
        #endregion

        #region Public Properties
        /// <summary>
        /// グローバルなMarkerDistanceThreshold
        /// </summary>
        public float GlobalMarkerDistanceThreshold
        {
            get => _globalMarkerDistanceThreshold;
            set
            {
                _globalMarkerDistanceThreshold = NormalizeHandObjectDistanceThreshold(value);
                OnSettingsChanged?.Invoke();
            }
        }

        /// <summary>
        /// 登録されているオブジェクト設定のリスト（読み取り専用）
        /// </summary>
        public IReadOnlyList<ObjectSettings> PerObjectSettings => _perObjectSettings;
        #endregion

        #region Events
        /// <summary>
        /// 設定値が変更されたときに発火するイベント
        /// </summary>
        public event Action OnSettingsChanged;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;

            NormalizeObjectSettings();

            if (_clearLegacyPlayerPrefsOnAwake)
            {
                ClearLegacyPlayerPrefs();
            }

            if (_forceZeroOffsetsOnAwake)
            {
                ZeroPositionOffsets();
                ZeroRotationOffsets();
            }

            OnSettingsChanged?.Invoke();

            if (_createRuntimeAdjustmentPanelOnAwake)
            {
                RuntimeOffsetAdjustmentPanel.EnsurePanel(this);
            }
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }
        #endregion

        #region Public Methods - Object Settings
        /// <summary>
        /// 指定したマーカーIDの設定を取得（存在しない場合はnull）
        /// </summary>
        public ObjectSettings GetSettingsForMarker(int markerId)
        {
            NormalizeObjectSettings();
            return _perObjectSettings.Find(s => s.markerId == markerId);
        }

        /// <summary>
        /// 指定したマーカーIDの設定を取得または作成
        /// </summary>
        public ObjectSettings GetOrCreateSettingsForMarker(int markerId)
        {
            NormalizeObjectSettings();
            var settings = GetSettingsForMarker(markerId);
            if (settings == null)
            {
                settings = new ObjectSettings(markerId);
                _perObjectSettings.Add(settings);
                OnSettingsChanged?.Invoke();
            }
            return settings;
        }

        /// <summary>
        /// 指定したマーカーIDの位置オフセットを設定
        /// </summary>
        public void SetPositionOffset(int markerId, Vector3 offset)
        {
            var settings = GetOrCreateSettingsForMarker(markerId);
            settings.positionOffset = offset;
            OnSettingsChanged?.Invoke();

            if (_enableDebugLog)
            {
                Debug.Log($"[TrackingDebugSettings] Marker {markerId} position offset: {offset}");
            }
        }

        /// <summary>
        /// 指定したマーカーIDの回転オフセットを設定
        /// </summary>
        public void SetRotationOffset(int markerId, Vector3 offset)
        {
            var settings = GetOrCreateSettingsForMarker(markerId);
            settings.rotationOffset = offset;
            OnSettingsChanged?.Invoke();

            if (_enableDebugLog)
            {
                Debug.Log($"[TrackingDebugSettings] Marker {markerId} rotation offset: {offset}");
            }
        }

        /// <summary>
        /// 指定したマーカーIDのスケールを設定
        /// </summary>
        public void SetScale(int markerId, float scale)
        {
            var settings = GetOrCreateSettingsForMarker(markerId);
            settings.scale = Mathf.Max(0.01f, scale);
            OnSettingsChanged?.Invoke();

            if (_enableDebugLog)
            {
                Debug.Log($"[TrackingDebugSettings] Marker {markerId} scale: {scale}");
            }
        }

        /// <summary>
        /// 登録されているマーカーIDのリストを取得
        /// </summary>
        public List<int> GetRegisteredMarkerIds()
        {
            var ids = new List<int>();
            foreach (var settings in _perObjectSettings)
            {
                ids.Add(settings.markerId);
            }
            return ids;
        }

        /// <summary>
        /// ArUcoTrackingAppCoordinatorから自動的にマーカーIDを登録
        /// </summary>
        public void RegisterMarkersFromCoordinator(ArUcoTrackingAppCoordinator coordinator)
        {
            if (coordinator == null)
            {
                return;
            }

            foreach (var pair in coordinator.MarkerGameObjectPairs)
            {
                GetOrCreateSettingsForMarker(pair.markerId);
            }

            NormalizeObjectSettings();
            OnSettingsChanged?.Invoke();
        }
        #endregion

        #region Public Methods - Log / Reset
        /// <summary>
        /// 現在の設定値を、Inspectorに書き写しやすい形式でログ出力する。
        /// 実機では FileLogger が persistentDataPath のファイルに記録するため、
        /// テスト後にログを確認して Unity の Inspector へ転記する。
        /// </summary>
        public void LogCurrentSettings()
        {
            var sb = new StringBuilder();
            sb.AppendLine("[TrackingDebugSettings] === Inspector転記用 / マーカー別オフセット ===");
            sb.AppendLine($"GlobalMarkerDistanceThreshold = {_globalMarkerDistanceThreshold:F3} m");
            if (_perObjectSettings.Count == 0)
            {
                sb.AppendLine("(登録マーカーなし)");
            }
            else
            {
                foreach (var s in _perObjectSettings)
                {
                    sb.AppendLine(
                        $"Marker {s.markerId}: " +
                        $"Pos({s.positionOffset.x:F4}, {s.positionOffset.y:F4}, {s.positionOffset.z:F4})  " +
                        $"Rot({s.rotationOffset.x:F2}, {s.rotationOffset.y:F2}, {s.rotationOffset.z:F2})  " +
                        $"Scale({s.scale:F3})");
                }
            }
            sb.Append("==========================================");
            Debug.Log(sb.ToString());
        }

        /// <summary>
        /// 全ての設定をデフォルトにリセット
        /// </summary>
        public void ResetToDefaults()
        {
            _globalMarkerDistanceThreshold = DEFAULT_HAND_OBJECT_DISTANCE_THRESHOLD;

            ZeroPositionOffsets();
            ZeroRotationOffsets();
            ResetScales();

            OnSettingsChanged?.Invoke();

            if (_enableDebugLog)
            {
                Debug.Log("[TrackingDebugSettings] Reset to defaults.");
            }
        }

        public void ResetAllPositionOffsets()
        {
            ZeroPositionOffsets();
            ZeroRotationOffsets();
            OnSettingsChanged?.Invoke();
        }

        /// <summary>
        /// 旧バージョンが PlayerPrefs に残した設定データを削除する。
        /// </summary>
        public void ClearLegacyPlayerPrefs()
        {
            int count = PlayerPrefs.GetInt(LEGACY_KEY_OBJECT_COUNT, 0);
            bool hadLegacyData = count > 0 || PlayerPrefs.HasKey(LEGACY_KEY_GLOBAL_THRESHOLD);

            PlayerPrefs.DeleteKey(LEGACY_KEY_GLOBAL_THRESHOLD);
            for (int i = 0; i < count; i++)
            {
                string prefix = LEGACY_KEY_PREFIX + $"Obj_{i}_";
                PlayerPrefs.DeleteKey(prefix + "MarkerId");
                PlayerPrefs.DeleteKey(prefix + "PosX");
                PlayerPrefs.DeleteKey(prefix + "PosY");
                PlayerPrefs.DeleteKey(prefix + "PosZ");
                PlayerPrefs.DeleteKey(prefix + "RotX");
                PlayerPrefs.DeleteKey(prefix + "RotY");
                PlayerPrefs.DeleteKey(prefix + "RotZ");
                PlayerPrefs.DeleteKey(prefix + "Scale");
            }
            PlayerPrefs.DeleteKey(LEGACY_KEY_OBJECT_COUNT);

            if (hadLegacyData)
            {
                PlayerPrefs.Save();
                if (_enableDebugLog)
                {
                    Debug.Log("[TrackingDebugSettings] Legacy PlayerPrefs settings removed.");
                }
            }
        }

        private static float NormalizeHandObjectDistanceThreshold(float value)
        {
            return value > 0f ? value : DEFAULT_HAND_OBJECT_DISTANCE_THRESHOLD;
        }

        private void ZeroPositionOffsets()
        {
            foreach (var s in _perObjectSettings)
            {
                s.positionOffset = Vector3.zero;
            }
        }

        private void ZeroRotationOffsets()
        {
            foreach (var s in _perObjectSettings)
            {
                s.rotationOffset = Vector3.zero;
            }
        }

        private void ResetScales()
        {
            foreach (var s in _perObjectSettings)
            {
                s.scale = 1.0f;
            }
        }

        private void NormalizeObjectSettings()
        {
            if (_perObjectSettings == null)
            {
                _perObjectSettings = new List<ObjectSettings>();
                return;
            }

            var seenMarkerIds = new HashSet<int>();
            for (int i = _perObjectSettings.Count - 1; i >= 0; i--)
            {
                ObjectSettings settings = _perObjectSettings[i];
                if (settings == null || settings.markerId < 0 || seenMarkerIds.Contains(settings.markerId))
                {
                    _perObjectSettings.RemoveAt(i);
                    continue;
                }

                settings.scale = Mathf.Max(0.01f, settings.scale);
                seenMarkerIds.Add(settings.markerId);
            }
        }
        #endregion
    }
}
