using UnityEngine;
using TryAR.ExerciseManage;

namespace TryAR.UI
{
    /// <summary>
    /// 個別指定した機器Colliderへの手の接触を、既存の学習対象選択へ変換する。
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class DeviceTouchInfoTrigger : MonoBehaviour
    {
        [Header("Study Target")]
        [Tooltip("接触時にStudyPlateへ表示する機器")]
        [SerializeField] private NetworkDeviceIdentity _targetDevice;

        [Tooltip("機器選択とStudyPlate通知を管理するマネージャー")]
        [SerializeField] private DeviceLearningManager _learningManager;

        [Header("Touch Filter")]
        [Tooltip("説明表示を起動できる接触相手のレイヤー")]
        [SerializeField] private LayerMask _touchLayers = 1 << 8;

        private bool _hasLoggedMissingReferences;

        private void OnTriggerEnter(Collider other)
        {
            HandleTouch(other);
        }

        private void OnCollisionEnter(Collision collision)
        {
            HandleTouch(collision.collider);
        }

        /// <summary>
        /// 接触相手が許可レイヤーなら、指定した機器の説明表示を選択する。
        /// </summary>
        public void HandleTouch(Collider other)
        {
            if (other == null || (_touchLayers.value & (1 << other.gameObject.layer)) == 0)
            {
                return;
            }

            if (_targetDevice == null || _learningManager == null)
            {
                if (!_hasLoggedMissingReferences)
                {
                    Debug.LogWarning(
                        $"[{nameof(DeviceTouchInfoTrigger)}] Target device or learning manager is not assigned on '{name}'.",
                        this);
                    _hasLoggedMissingReferences = true;
                }

                return;
            }

            if (ReferenceEquals(_learningManager.CurrentSelectedTarget, _targetDevice))
            {
                return;
            }

            _learningManager.SelectDevice(_targetDevice);
        }
    }
}
