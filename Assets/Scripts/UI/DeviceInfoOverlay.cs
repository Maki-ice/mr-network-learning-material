using TMPro;
using UnityEngine;

namespace TryAR.UI
{
    /// <summary>
    /// World-space overlay that shows device information near the selected object.
    /// </summary>
    public class DeviceInfoOverlay : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject _panel;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _descriptionText;
        [SerializeField] private TMP_Text _portInfoText;

        [Header("Billboard Settings")]
        [SerializeField] private bool _enableBillboard = true;
        [SerializeField] private float _billboardSmoothSpeed = 5f;

        [Header("Position Settings")]
        [SerializeField] private Vector3 _offsetFromCamera = new Vector3(0f, 0f, 0.5f);
        [SerializeField] private bool _followSelectedDevice = true;
        [SerializeField] private Vector3 _deviceOffset = new Vector3(0f, 0.3f, 0f);

        private Camera _mainCamera;
        private Transform _targetDevice;
        private bool _isVisible;

        private void Awake()
        {
            _mainCamera = Camera.main;
            Hide();
        }

        private void LateUpdate()
        {
            if (!_isVisible)
            {
                return;
            }

            UpdateBillboard();
            UpdatePosition();
        }

        public void Show(DeviceType type)
        {
            Show(type, null);
        }

        public void Show(DeviceType type, Transform targetDevice)
        {
            _targetDevice = targetDevice;
            _isVisible = true;

            if (_panel != null)
            {
                _panel.SetActive(true);
            }

            UpdateUIContent(DeviceInfoDatabase.GetInfo(type));
            Debug.Log($"[DeviceInfoOverlay] Showing info for: {type}");
        }

        public void Hide()
        {
            _isVisible = false;
            _targetDevice = null;

            if (_panel != null)
            {
                _panel.SetActive(false);
            }

            Debug.Log("[DeviceInfoOverlay] Hidden");
        }

        public void Toggle(DeviceType type, Transform targetDevice = null)
        {
            if (_isVisible)
            {
                Hide();
                return;
            }

            Show(type, targetDevice);
        }

        private void UpdateUIContent(DeviceInfoDatabase.DeviceInfo info)
        {
            if (_titleText != null)
            {
                _titleText.text = info.Title;
            }

            if (_descriptionText != null)
            {
                _descriptionText.text = info.Description;
            }

            if (_portInfoText != null)
            {
                _portInfoText.text = info.GetFormattedPortInfo();
            }
        }

        private void UpdateBillboard()
        {
            if (!_enableBillboard || _mainCamera == null)
            {
                return;
            }

            Vector3 directionToCamera = _mainCamera.transform.position - transform.position;
            directionToCamera.y = 0f;

            if (directionToCamera == Vector3.zero)
            {
                return;
            }

            Quaternion targetRotation = Quaternion.LookRotation(-directionToCamera);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                Time.deltaTime * _billboardSmoothSpeed);
        }

        private void UpdatePosition()
        {
            if (_followSelectedDevice && _targetDevice != null)
            {
                transform.position = _targetDevice.position + _deviceOffset;
                return;
            }

            if (_mainCamera != null)
            {
                transform.position = _mainCamera.transform.position + _mainCamera.transform.TransformDirection(_offsetFromCamera);
            }
        }

#if UNITY_EDITOR
        [ContextMenu("Test Show - Router")]
        private void TestShowRouter()
        {
            Show(DeviceType.Router);
        }

        [ContextMenu("Test Show - ONU")]
        private void TestShowONU()
        {
            Show(DeviceType.ONU);
        }

        [ContextMenu("Test Hide")]
        private void TestHide()
        {
            Hide();
        }
#endif
    }
}
