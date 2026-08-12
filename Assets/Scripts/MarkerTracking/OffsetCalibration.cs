using UnityEngine;
using System;

namespace TryAR.MarkerTracking
{
    /// <summary>
    /// ArUcoマーカーで配置される仮想オブジェクトの位置・回転オフセットを管理するシングルトン。
    /// 値の「正本」は Inspector の SerializeField。実機ではランタイムで一時的に調整して
    /// 良い値を探り、その値を <see cref="LogCurrentOffsets"/> でログに出力する。
    /// ログに残した値を Unity の Inspector に書き写すことで設定を確定させる運用。
    /// （PlayerPrefs などの永続ストレージには保存しない。）
    /// </summary>
    public class OffsetCalibration : MonoBehaviour
    {
        #region Singleton
        private static OffsetCalibration _instance;
        public static OffsetCalibration Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindAnyObjectByType<OffsetCalibration>();
                }
                return _instance;
            }
        }
        #endregion

        #region Legacy PlayerPrefs Keys (cleanup only)
        // 旧実装で使用していたキー。Awakeで掃除するためだけに残している。
        private const string LEGACY_KEY_POS_X = "OffsetCalibration_PosX";
        private const string LEGACY_KEY_POS_Y = "OffsetCalibration_PosY";
        private const string LEGACY_KEY_POS_Z = "OffsetCalibration_PosZ";
        private const string LEGACY_KEY_ROT_X = "OffsetCalibration_RotX";
        private const string LEGACY_KEY_ROT_Y = "OffsetCalibration_RotY";
        private const string LEGACY_KEY_ROT_Z = "OffsetCalibration_RotZ";
        #endregion

        #region Serialized Fields
        [Header("Position Offset (meters)")]
        [Tooltip("実機で調整したあとログに出た値をここに書き写す（正本）")]
        [SerializeField] private float _positionOffsetX = 0f;
        [SerializeField] private float _positionOffsetY = 0f;
        [SerializeField] private float _positionOffsetZ = 0f;

        [Header("Rotation Offset (degrees)")]
        [Tooltip("実機で調整したあとログに出た値をここに書き写す（正本）")]
        [SerializeField] private float _rotationOffsetX = 0f;
        [SerializeField] private float _rotationOffsetY = 0f;
        [SerializeField] private float _rotationOffsetZ = 0f;

        [Header("Settings")]
        [Tooltip("起動時にオフセットを強制的にゼロへ（デバッグ用）")]
        [SerializeField] private bool _forceZeroOffsetsOnAwake = false;
        [Tooltip("起動時に旧バージョンの PlayerPrefs に残ったオフセットを削除する")]
        [SerializeField] private bool _clearLegacyPlayerPrefsOnAwake = true;

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLog = false;
        #endregion

        #region Public Properties
        /// <summary>
        /// 現在の位置オフセット (World座標系)
        /// </summary>
        public Vector3 PositionOffset
        {
            get => new Vector3(_positionOffsetX, _positionOffsetY, _positionOffsetZ);
            set
            {
                _positionOffsetX = value.x;
                _positionOffsetY = value.y;
                _positionOffsetZ = value.z;
                OnOffsetChanged?.Invoke();
            }
        }

        /// <summary>
        /// 現在の回転オフセット (Euler角)
        /// </summary>
        public Vector3 RotationOffset
        {
            get => new Vector3(_rotationOffsetX, _rotationOffsetY, _rotationOffsetZ);
            set
            {
                _rotationOffsetX = value.x;
                _rotationOffsetY = value.y;
                _rotationOffsetZ = value.z;
                OnOffsetChanged?.Invoke();
            }
        }

        /// <summary>
        /// 個別の位置オフセット値 (UI連携用)
        /// </summary>
        public float PositionX
        {
            get => _positionOffsetX;
            set
            {
                _positionOffsetX = value;
                OnOffsetChanged?.Invoke();
            }
        }

        public float PositionY
        {
            get => _positionOffsetY;
            set
            {
                _positionOffsetY = value;
                OnOffsetChanged?.Invoke();
            }
        }

        public float PositionZ
        {
            get => _positionOffsetZ;
            set
            {
                _positionOffsetZ = value;
                OnOffsetChanged?.Invoke();
            }
        }

        /// <summary>
        /// 個別の回転オフセット値 (UI連携用)
        /// </summary>
        public float RotationX
        {
            get => _rotationOffsetX;
            set
            {
                _rotationOffsetX = value;
                OnOffsetChanged?.Invoke();
            }
        }

        public float RotationY
        {
            get => _rotationOffsetY;
            set
            {
                _rotationOffsetY = value;
                OnOffsetChanged?.Invoke();
            }
        }

        public float RotationZ
        {
            get => _rotationOffsetZ;
            set
            {
                _rotationOffsetZ = value;
                OnOffsetChanged?.Invoke();
            }
        }
        #endregion

        #region Events
        /// <summary>
        /// オフセット値が変更されたときに発火するイベント
        /// </summary>
        public event Action OnOffsetChanged;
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

            if (_clearLegacyPlayerPrefsOnAwake)
            {
                ClearLegacyPlayerPrefs();
            }

            if (_forceZeroOffsetsOnAwake)
            {
                ResetToZero();
            }

            OnOffsetChanged?.Invoke();
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }
        #endregion

        #region Public Methods
        /// <summary>
        /// 現在のオフセット値を、Inspectorに書き写しやすい形式でログ出力する。
        /// 実機では FileLogger が persistentDataPath のファイルに記録するため、
        /// テスト後にログを確認して Unity の Inspector へ転記する。
        /// </summary>
        public void LogCurrentOffsets()
        {
            Debug.Log(
                "[OffsetCalibration] === Inspector転記用 / 全体オフセット ===\n" +
                $"Position Offset  X={_positionOffsetX:F4}  Y={_positionOffsetY:F4}  Z={_positionOffsetZ:F4}\n" +
                $"Rotation Offset  X={_rotationOffsetX:F2}  Y={_rotationOffsetY:F2}  Z={_rotationOffsetZ:F2}\n" +
                "==========================================");
        }

        /// <summary>
        /// 全てのオフセットをゼロにリセット
        /// </summary>
        public void ResetToZero()
        {
            _positionOffsetX = 0f;
            _positionOffsetY = 0f;
            _positionOffsetZ = 0f;
            _rotationOffsetX = 0f;
            _rotationOffsetY = 0f;
            _rotationOffsetZ = 0f;

            OnOffsetChanged?.Invoke();

            if (_enableDebugLog)
            {
                Debug.Log("[OffsetCalibration] Reset to zero.");
            }
        }

        /// <summary>
        /// 旧バージョンが PlayerPrefs に残したオフセットデータを削除する。
        /// </summary>
        public void ClearLegacyPlayerPrefs()
        {
            bool hadLegacyData =
                PlayerPrefs.HasKey(LEGACY_KEY_POS_X) || PlayerPrefs.HasKey(LEGACY_KEY_POS_Y) ||
                PlayerPrefs.HasKey(LEGACY_KEY_POS_Z) || PlayerPrefs.HasKey(LEGACY_KEY_ROT_X) ||
                PlayerPrefs.HasKey(LEGACY_KEY_ROT_Y) || PlayerPrefs.HasKey(LEGACY_KEY_ROT_Z);

            PlayerPrefs.DeleteKey(LEGACY_KEY_POS_X);
            PlayerPrefs.DeleteKey(LEGACY_KEY_POS_Y);
            PlayerPrefs.DeleteKey(LEGACY_KEY_POS_Z);
            PlayerPrefs.DeleteKey(LEGACY_KEY_ROT_X);
            PlayerPrefs.DeleteKey(LEGACY_KEY_ROT_Y);
            PlayerPrefs.DeleteKey(LEGACY_KEY_ROT_Z);

            if (hadLegacyData)
            {
                PlayerPrefs.Save();
                if (_enableDebugLog)
                {
                    Debug.Log("[OffsetCalibration] Legacy PlayerPrefs offset data removed.");
                }
            }
        }
        #endregion
    }
}
