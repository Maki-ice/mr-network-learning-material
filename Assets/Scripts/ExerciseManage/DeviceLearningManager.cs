using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;
using Oculus.Interaction;

namespace TryAR.ExerciseManage
{
    /// <summary>
    /// デバイス学習モードのメインマネージャー。
    /// ユーザーがネットワーク機器を選択・回転して学習できる機能を提供。
    /// </summary>
    public class DeviceLearningManager : MonoBehaviour
    {
        #region Serialized Fields
        [Header("Device References")]
        [SerializeField] private List<NetworkDeviceIdentity> _devices = new List<NetworkDeviceIdentity>();
        [SerializeField] private List<NetworkCableIdentity> _cables = new List<NetworkCableIdentity>();

        [Header("Selection Settings")]
        [SerializeField] private Color _highlightColor = new Color(0.5f, 0.8f, 1f, 1f);
        [SerializeField] private float _highlightEmissionIntensity = 0.5f;

        [Header("Events")]
        [SerializeField] private UnityEvent<DeviceType> _onDeviceSelected;
        [SerializeField] private UnityEvent _onDeviceDeselected;
        #endregion

        #region Private Fields
        private IStudyTarget _currentSelectedTarget;
        private List<IStudyTarget> _allTargets = new List<IStudyTarget>();
        private Camera _mainCamera;
        #endregion

        #region Properties
        /// <summary>
        /// 現在選択中のデバイス/ケーブル
        /// </summary>
        public IStudyTarget CurrentSelectedTarget => _currentSelectedTarget;

        /// <summary>
        /// 旧互換用：現在選択中のデバイス
        /// </summary>
        public NetworkDeviceIdentity CurrentSelectedDevice => _currentSelectedTarget as NetworkDeviceIdentity;

        /// <summary>
        /// デバイス選択時のイベント
        /// </summary>
        public UnityEvent<DeviceType> OnDeviceSelected => _onDeviceSelected;

        /// <summary>
        /// デバイス選択解除時のイベント
        /// </summary>
        public UnityEvent OnDeviceDeselected => _onDeviceDeselected;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            _mainCamera = Camera.main;
            
            // シーン内から自動検索
            AutoFindTargets();
        }

        private void Start()
        {
            // 各ターゲットにインタラクション検出を設定
            SetupTargetInteractions();
        }
        #endregion

        #region Initialization
        /// <summary>
        /// シーン内のNetworkDeviceIdentityとNetworkCableIdentityを自動検索
        /// </summary>
        private void AutoFindTargets()
        {
            _allTargets.Clear();

            // まずインスペクターで手動登録されたものを追加
            foreach (var device in _devices)
            {
                if (device != null && !_allTargets.Contains(device)) _allTargets.Add(device);
            }
            foreach (var cable in _cables)
            {
                if (cable != null && !_allTargets.Contains(cable)) _allTargets.Add(cable);
            }

            // シーン内から自動検索して追加（手動登録と重複しないようにチェック）
            var foundDevices = FindObjectsByType<NetworkDeviceIdentity>(FindObjectsSortMode.None);
            foreach (var device in foundDevices)
            {
                if (!_allTargets.Contains(device)) _allTargets.Add(device);
            }

            var foundCables = FindObjectsByType<NetworkCableIdentity>(FindObjectsSortMode.None);
            foreach (var cable in foundCables)
            {
                if (!_allTargets.Contains(cable)) _allTargets.Add(cable);
            }

            Debug.Log($"[DeviceLearningManager] Targets registered: {_allTargets.Count} total (Devices: {foundDevices.Length + _devices.Count}, Cables: {foundCables.Length + _cables.Count})");
        }

        /// <summary>
        /// 各ターゲットにインタラクション検出を設定
        /// </summary>
        private void SetupTargetInteractions()
        {
            foreach (var target in _allTargets)
            {
                if (target == null || target.GameObject == null) continue;

                var go = target.GameObject;

                // Grabイベント（子オブジェクトも検索）
                var grabbables = go.GetComponentsInChildren<Grabbable>();
                foreach (var grabbable in grabbables)
                {
                    grabbable.WhenPointerEventRaised += (args) =>
                    {
                        if (args.Type == PointerEventType.Select) SelectTarget(target);
                    };
                }

                // Poke（子オブジェクトも検索）
                var pokeInteractables = go.GetComponentsInChildren<PokeInteractable>();
                foreach (var pokeInteractable in pokeInteractables)
                {
                    pokeInteractable.WhenPointerEventRaised += (args) =>
                    {
                        if (args.Type == PointerEventType.Select) SelectTarget(target);
                    };
                }

                // Ray（子オブジェクトも検索）
                var rayInteractables = go.GetComponentsInChildren<RayInteractable>();
                foreach (var rayInteractable in rayInteractables)
                {
                    rayInteractable.WhenPointerEventRaised += (args) =>
                    {
                        if (args.Type == PointerEventType.Select) SelectTarget(target);
                    };
                }
            }
        }
        #endregion

        #region Target Selection
        /// <summary>
        /// ターゲットを選択状態にする
        /// </summary>
        public void SelectTarget(IStudyTarget target)
        {
            if (target == null) return;

            // 同じものを再選択した場合は選択解除
            if (_currentSelectedTarget == target)
            {
                DeselectCurrentTarget();
                return;
            }

            // 前の選択を解除
            if (_currentSelectedTarget != null)
            {
                RemoveHighlight(_currentSelectedTarget);
            }

            // 新しいターゲットを選択
            _currentSelectedTarget = target;
            ApplyHighlight(target);

            Debug.Log($"[DeviceLearningManager] Selected: {target.TargetDisplayName} ({target.TargetCategory})");
            _onDeviceSelected?.Invoke(target.TargetCategory);
        }

        /// <summary>
        /// 旧互換用：デバイスを選択状態にする
        /// </summary>
        public void SelectDevice(NetworkDeviceIdentity device) => SelectTarget(device);

        /// <summary>
        /// 現在の選択を解除
        /// </summary>
        public void DeselectCurrentTarget()
        {
            if (_currentSelectedTarget == null) return;

            RemoveHighlight(_currentSelectedTarget);
            _currentSelectedTarget = null;

            Debug.Log("[DeviceLearningManager] Target deselected");
            _onDeviceDeselected?.Invoke();
        }

        /// <summary>
        /// 旧互換用：選択解除
        /// </summary>
        public void DeselectCurrentDevice() => DeselectCurrentTarget();
        #endregion

        #region Highlight Effects
        private void ApplyHighlight(IStudyTarget target)
        {
            if (target == null || target.GameObject == null) return;

            var renderers = target.GameObject.GetComponentsInChildren<Renderer>();
            foreach (var renderer in renderers)
            {
                foreach (var material in renderer.materials)
                {
                    material.EnableKeyword("_EMISSION");
                    material.SetColor("_EmissionColor", _highlightColor * _highlightEmissionIntensity);
                }
            }
        }

        private void RemoveHighlight(IStudyTarget target)
        {
            if (target == null || target.GameObject == null) return;

            var renderers = target.GameObject.GetComponentsInChildren<Renderer>();
            foreach (var renderer in renderers)
            {
                foreach (var material in renderer.materials)
                {
                    material.SetColor("_EmissionColor", Color.black);
                }
            }
        }
        #endregion

        #region Public Utility Methods
        /// <summary>
        /// 指定されたデバイスがこのマネージャーに登録されているか確認
        /// </summary>
        public bool HasDevice(NetworkDeviceIdentity device)
        {
            return _devices.Contains(device);
        }

        /// <summary>
        /// デバイスを追加
        /// </summary>
        public void AddDevice(NetworkDeviceIdentity device)
        {
            if (device != null && !_devices.Contains(device))
            {
                _devices.Add(device);


            }
        }

        /// <summary>
        /// 登録されているデバイス一覧を取得
        /// </summary>
        public List<NetworkDeviceIdentity> GetAllDevices()
        {
            return new List<NetworkDeviceIdentity>(_devices);
        }
        #endregion
    }
}
