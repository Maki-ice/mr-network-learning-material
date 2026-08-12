using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TryAR.ExerciseManage;

namespace TryAR.UI
{
    /// <summary>
    /// NW学習シーンのコントローラー。
    /// StudyPlateにデバイス情報を表示し、FinishButtonでメニューに戻る機能を提供する。
    /// </summary>
    public class NWStudySceneController : MonoBehaviour
    {
        #region Serialized Fields
        [Header("Device Learning")]
        [SerializeField] private DeviceLearningManager _learningManager;

        [Header("StudyPlate References")]
        [Tooltip("デバイス情報を表示するStudyPlateパネル")]
        [SerializeField] private GameObject _studyPlate;
        
        [Tooltip("デバイス名を表示するテキスト")]
        [SerializeField] private TMP_Text _titleText;
        
        [Tooltip("デバイスの説明を表示するテキスト")]
        [SerializeField] private TMP_Text _descriptionText;
        
        [Header("Navigation")]
        [Tooltip("メニューに戻るボタン")]
        [SerializeField] private Button _finishButton;
        
        [Header("Legacy (Optional)")]
        [SerializeField] private DeviceInfoOverlay _infoOverlay;

        [Header("Editor Preview")]
        [Tooltip("エディタ上でのプレビューを有効にする")]
        [SerializeField] private bool _enablePreview = true;
        [Tooltip("プレビュー表示するデバイスタイプ")]
        [SerializeField] private DeviceType _previewDevice = DeviceType.None;
        #endregion

        #region Unity Lifecycle
        private void OnValidate()
        {
            // 再生中でない場合のみ、インスペクターの変更を即座に反映
            if (_enablePreview && !Application.isPlaying)
            {
                // まだ参照がセットされていない可能性を考慮
                if (_titleText != null || _descriptionText != null)
                {
                    ShowDeviceInfo(_previewDevice);
                }
            }
        }

        private void Start()
        {
            InitializeDeviceLearningManager();
            InitializeFinishButton();
            SetDefaultStudyPlateContent();
            
            Debug.Log("[NWStudySceneController] Initialized");
        }

        private void OnDestroy()
        {
            if (_learningManager != null)
            {
                _learningManager.OnDeviceSelected.RemoveListener(OnDeviceSelected);
                _learningManager.OnDeviceDeselected.RemoveListener(OnDeviceDeselected);
            }
            
            if (_finishButton != null)
            {
                _finishButton.onClick.RemoveListener(OnFinishButtonClicked);
            }
        }
        #endregion

        #region Initialization
        private void InitializeDeviceLearningManager()
        {
            // DeviceLearningManagerの自動検索
            if (_learningManager == null)
            {
                _learningManager = FindFirstObjectByType<DeviceLearningManager>();
            }
            
            if (_learningManager != null)
            {
                _learningManager.OnDeviceSelected.AddListener(OnDeviceSelected);
                _learningManager.OnDeviceDeselected.AddListener(OnDeviceDeselected);
                Debug.Log("[NWStudySceneController] DeviceLearningManager connected");
            }
            else
            {
                Debug.LogWarning("[NWStudySceneController] DeviceLearningManager not found!");
            }
        }
        
        private void InitializeFinishButton()
        {
            // FinishButtonの自動検索
            if (_finishButton == null && _studyPlate != null)
            {
                _finishButton = FindChildComponent<Button>(_studyPlate.transform, "FinishButton");
            }
            
            if (_finishButton != null)
            {
                _finishButton.onClick.AddListener(OnFinishButtonClicked);
                Debug.Log("[NWStudySceneController] FinishButton connected");
            }
            else
            {
                Debug.LogWarning("[NWStudySceneController] FinishButton not found!");
            }
        }
        
        private void SetDefaultStudyPlateContent()
        {
            // 初期状態のテキストを設定
            if (_titleText != null)
            {
                _titleText.text = "デバイスを選択してください";
            }
            if (_descriptionText != null)
            {
                _descriptionText.text = "機器をタップまたは掴むと、詳細情報が表示されます。";
            }
        }
        #endregion

        #region Event Handlers
        /// <summary>
        /// デバイスが選択された時 - StudyPlateに情報を表示
        /// </summary>
        private void OnDeviceSelected(DeviceType deviceType)
        {
            Debug.Log($"[NWStudySceneController] Device selected: {deviceType}");
            
            // StudyPlateのテキストを更新
            ShowDeviceInfo(deviceType);
            
            // レガシー: DeviceInfoOverlayも更新（互換性のため）
            if (_infoOverlay != null)
            {
                Transform targetTransform = null;
                if (_learningManager != null && _learningManager.CurrentSelectedDevice != null)
                {
                    targetTransform = _learningManager.CurrentSelectedDevice.transform;
                }
                _infoOverlay.Show(deviceType, targetTransform);
            }
        }

        /// <summary>
        /// デバイス選択が解除された時
        /// </summary>
        private void OnDeviceDeselected()
        {
            Debug.Log("[NWStudySceneController] Device deselected");
            
            // デフォルトのコンテンツに戻す
            SetDefaultStudyPlateContent();
            
            // レガシー: DeviceInfoOverlayを非表示
            if (_infoOverlay != null)
            {
                _infoOverlay.Hide();
            }
        }
        
        /// <summary>
        /// FinishButtonがクリックされた時 - StartSceneに戻る
        /// </summary>
        public void OnFinishButtonClicked()
        {
            Debug.Log("[NWStudySceneController] FinishButton clicked - returning to StartScene");

            if (GameSceneManager.Instance != null)
            {
                GameSceneManager.Instance.LoadStartScene();
            }
            else
            {
                Debug.LogWarning("[NWStudySceneController] GameSceneManager not found!");
                // フォールバック: 直接シーンをロード
                UnityEngine.SceneManagement.SceneManager.LoadScene(GameSceneManager.SCENE_START);
            }
        }
        
        /// <summary>
        /// 戻るボタンがクリックされた時（レガシー互換）
        /// </summary>
        public void OnBackButtonClicked()
        {
            OnFinishButtonClicked();
        }
        #endregion

        #region Private Methods
        /// <summary>
        /// StudyPlateにデバイス情報を表示
        /// </summary>
        private void ShowDeviceInfo(DeviceType deviceType)
        {
            var info = DeviceInfoDatabase.GetInfo(deviceType);
            
            if (_titleText != null)
            {
                _titleText.text = info.Title;
            }
            
            if (_descriptionText != null)
            {
                _descriptionText.text = info.Description;
            }
        }
        
        /// <summary>
        /// 子オブジェクトからコンポーネントを再帰検索
        /// </summary>
        private T FindChildComponent<T>(Transform parent, string name) where T : Component
        {
            foreach (Transform child in parent)
            {
                if (child.name == name)
                {
                    var component = child.GetComponent<T>();
                    if (component != null) return component;
                }
                
                var found = FindChildComponent<T>(child, name);
                if (found != null) return found;
            }
            return null;
        }
        #endregion
    }
}
