using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TryAR.PlantUML;
using TryAR.Snap;

namespace TryAR.ExerciseManage
{
    /// <summary>
    /// 演習シーンの統合UIパネルを制御するクラス。
    /// 3つのパネル（問題、ヒント/フィードバック、接続図）を横並びで表示し、
    /// 接続図の更新と演習完了時のフィードバックボタン有効化を担当する。
    /// 
    /// 使用方法：
    /// - ボタンのOnClickイベントにRefreshDiagram()やOnExerciseCompleted()を直接登録可能
    /// - 依存関係は自動検出されるため、Inspectorでの設定は不要
    /// </summary>
    public class ExercisePanelController : MonoBehaviour
    {
        #region Singleton

        private static ExercisePanelController _instance;
        
        /// <summary>
        /// シングルトンインスタンス（OnClickイベントから静的メソッドを呼び出すため）
        /// </summary>
        public static ExercisePanelController Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindFirstObjectByType<ExercisePanelController>();
                }
                return _instance;
            }
        }

        #endregion

        #region Scene References

        [Header("Scene References")]
        [SerializeField] private GameObject _problemPanel;
        [SerializeField] private GameObject _hintFeedbackPanel;
        [SerializeField] private GameObject _diagramPanel;
        [SerializeField] private GameObject _feedbackPanel;
        [SerializeField] private TextMeshProUGUI _problemText;
        [SerializeField] private TextMeshProUGUI _hintDisplayText;
        [SerializeField] private TextMeshProUGUI _feedbackDisplayText;
        [SerializeField] private Button _requestFeedbackButton;
        [SerializeField] private RawImage _diagramImage;
        [SerializeField] private RawImage _playerDiagramDisplay;
        [SerializeField] private RawImage _correctDiagramDisplay;
        [SerializeField] private PlantUMLRenderer _diagramRenderer;
        [SerializeField] private NetworkDiagramExporter _diagramExporter;
        [SerializeField] private NetworkExerciseManager _exerciseManager;
        [SerializeField] private ExerciseFeedbackFlowController _feedbackFlowController;

        #endregion

        #region Settings

        [Header("Settings")]
        [Tooltip("演習完了前はフィードバック部分を無効化するか")]
        [SerializeField] private bool _disableFeedbackBeforeCompletion = true;

        [Header("Panel Names (for auto-detection)")]
        [Tooltip("問題パネルの名前")]
        [SerializeField] private string _problemPanelName = "ProblemPanel";
        
        [Tooltip("ヒント/フィードバックパネルの名前")]
        [SerializeField] private string _hintFeedbackPanelName = "AIHintPanel";
        
        [Tooltip("接続図パネルの名前")]
        [SerializeField] private string _diagramPanelName = "ConnectionPanel";

        [Tooltip("演習完了時に表示する独立したフィードバックパネルの名前")]
        [SerializeField] private string _feedbackPanelName = "FeedBackPanel";

        [Header("FeedBackPanel 内の接続図表示先")]
        [Tooltip("PlayerConnectionPanel内ねDiagramDisplayの名前")]
        [SerializeField] private string _playerDiagramPanelName = "PlayerConnectionPanel";
        
        [Tooltip("CorrectConnectionPanel内ねDiagramDisplayの名前")]
        [SerializeField] private string _correctDiagramPanelName = "CorrectConnectionPanel";
        
        [Tooltip("図表示用RawImageの名前")]
        [SerializeField] private string _diagramDisplayName = "DiagramDisplay";

        [SerializeField] private Button _checkButton;
        [SerializeField] private Button _finishButton;
        [SerializeField] private Button _generateUMLButton;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            _instance = this;
        }

        private void Start()
        {
            AutoDetectAllReferences();
            InitializePanels();

            if (_checkButton != null)
                _checkButton.onClick.AddListener(OnCheckButtonClicked);

            if (_finishButton != null)
                _finishButton.onClick.AddListener(OnFinishButtonClicked);

            if (_generateUMLButton != null)
                _generateUMLButton.onClick.AddListener(RefreshDiagram);

            SetupFeedbackPanelReferences();
            LogMissingSceneReferences();

            var realtimeDiagram = FindFirstObjectByType<TryAR.PlantUML.RealtimeConnectionDiagram>();
            if (realtimeDiagram == null)
            {
                SnapZoneManager.OnConnectionChanged += OnConnectionChangedLegacy;
                Debug.Log("[ExercisePanelController] RealtimeConnectionDiagram not found, enabling legacy connection change handling.");
            }

            Debug.Log("[ExercisePanelController] Started.");
        }

        private void OnDestroy()
        {
            // イベント購読解除（旧式）
            SnapZoneManager.OnConnectionChanged -= OnConnectionChangedLegacy;
            
            if (_instance == this)
            {
                _instance = null;
            }
        }
        
        /// <summary>
        /// 接続状態が変化した時に呼び出される（旧式フォールバック用）
        /// </summary>
        private void OnConnectionChangedLegacy()
        {
            RefreshDiagram();
            Debug.Log("[ExercisePanelController] 接続変化を検知(Legacy) - 図を自動更新しました");
        }

        #endregion

        #region Auto Detection

        private void AutoDetectAllReferences()
        {
            ResolveCoreDependencies();
            AutoDetectPanels();
            AutoDetectUIElements();
        }

        private void ResolveCoreDependencies()
        {
            if (_diagramExporter == null)
                _diagramExporter = FindFirstObjectByType<NetworkDiagramExporter>();

            if (_exerciseManager == null)
                _exerciseManager = FindFirstObjectByType<NetworkExerciseManager>();

            if (_diagramRenderer == null)
                _diagramRenderer = FindFirstObjectByType<PlantUMLRenderer>();

            if (_feedbackFlowController == null)
                _feedbackFlowController = GetComponent<ExerciseFeedbackFlowController>();
        }


        private void AutoDetectPanels()
        {
            if (_problemPanel == null)
            {
                var panel = FindChildByName(transform, _problemPanelName);
                // フォールバック: 旧名称 "PlrblemPanel" も試す
                if (panel == null) panel = FindChildByName(transform, "PlrblemPanel");
                if (panel != null) _problemPanel = panel.gameObject;
            }
            
            if (_hintFeedbackPanel == null)
            {
                var panel = FindChildByName(transform, _hintFeedbackPanelName);
                if (panel != null) _hintFeedbackPanel = panel.gameObject;
            }
            
            if (_diagramPanel == null)
            {
                var panel = FindChildByName(transform, _diagramPanelName);
                if (panel != null) _diagramPanel = panel.gameObject;
            }
        }

        private void AutoDetectUIElements()
        {
            // 問題テキストを検出
            if (_problemPanel != null && _problemText == null)
            {
                _problemText = FindComponentInChildren<TextMeshProUGUI>(_problemPanel.transform, "ProblemText");
                if (_problemText == null)
                    _problemText = _problemPanel.GetComponentInChildren<TextMeshProUGUI>();
            }

            // ヒント/フィードバック関連を検出
            if (_hintFeedbackPanel != null)
            {
                if (_hintDisplayText == null)
                {
                    _hintDisplayText = FindComponentInChildren<TextMeshProUGUI>(_hintFeedbackPanel.transform, "HintText");
                    if (_hintDisplayText == null)
                        _hintDisplayText = FindComponentInChildren<TextMeshProUGUI>(_hintFeedbackPanel.transform, "HintDisplayText");
                }
                
                if (_feedbackDisplayText == null)
                {
                    _feedbackDisplayText = FindComponentInChildren<TextMeshProUGUI>(_hintFeedbackPanel.transform, "FeedbackText");
                    if (_feedbackDisplayText == null)
                        _feedbackDisplayText = FindComponentInChildren<TextMeshProUGUI>(_hintFeedbackPanel.transform, "FeedbackDisplayText");
                }
                
                if (_requestFeedbackButton == null)
                {
                    _requestFeedbackButton = FindComponentInChildren<Button>(_hintFeedbackPanel.transform, "FeedbackButton");
                    if (_requestFeedbackButton == null)
                        _requestFeedbackButton = FindComponentInChildren<Button>(_hintFeedbackPanel.transform, "RequestFeedbackButton");
                }
            }

            // 接続図関連を検出
            if (_diagramPanel != null && _diagramImage == null)
            {
                _diagramImage = FindComponentInChildren<RawImage>(_diagramPanel.transform, "DiagramImage");
                if (_diagramImage == null)
                    _diagramImage = _diagramPanel.GetComponentInChildren<RawImage>();
            }

            // ボタンの検出
            if (_checkButton == null)
            {
                _checkButton = FindComponentInChildren<Button>(transform, "CheckButton");
            }

            if (_finishButton == null)
            {
                _finishButton = FindComponentInChildren<Button>(transform, "FinishButton");
            }

            if (_generateUMLButton == null)
            {
                _generateUMLButton = FindComponentInChildren<Button>(transform, "GenerateUMLButton");
                if (_generateUMLButton == null)
                    _generateUMLButton = FindComponentInChildren<Button>(transform, "RefreshButton");
            }
        }

        private Transform FindChildByName(Transform parent, string name)
        {
            foreach (Transform child in parent)
            {
                if (child.name == name)
                    return child;
                var result = FindChildByName(child, name);
                if (result != null)
                    return result;
            }
            return null;
        }

        private T FindComponentInChildren<T>(Transform parent, string objectName) where T : Component
        {
            var child = FindChildByName(parent, objectName);
            return child != null ? child.GetComponent<T>() : null;
        }

        #endregion

        #region Initialization

        private bool UsesUnifiedFinishButtonForFeedback()
        {
            return _requestFeedbackButton != null &&
                   _finishButton != null &&
                   _requestFeedbackButton == _finishButton;
        }

        private void InitializePanels()
        {
            // フィードバックボタンの初期状態設定
            if (_disableFeedbackBeforeCompletion &&
                _requestFeedbackButton != null &&
                !UsesUnifiedFinishButtonForFeedback())
            {
                _requestFeedbackButton.interactable = false;
            }

            // すべてのパネルを表示
            ShowAllPanels();
        }

        private void ShowAllPanels()
        {
            // 名前で指定された主要パネルを表示
            SetPanelActive(_problemPanel, true);
            SetPanelActive(_hintFeedbackPanel, true);
            SetPanelActive(_diagramPanel, true);
            
            // さらに、ExercisePanelの子要素をすべて強制的に表示する（ユーザー要望）
            // これにより、名前が一致しないパネルや追加されたパネルも表示されるようになる
            foreach (Transform child in transform)
            {
                child.gameObject.SetActive(true);
            }
            
            RefreshDiagram();
            Debug.Log("[ExercisePanelController] All child panels set to active.");
        }

        private void SetPanelActive(GameObject panel, bool isActive)
        {
            if (panel != null)
            {
                panel.SetActive(isActive);
            }
        }

        #endregion

        #region Public Event Handlers

        public void OnCheckButtonClicked()
        {
            if (_exerciseManager != null)
            {
                _exerciseManager.OnCheckButtonClicked();
            }
        }

        /// <summary>
        /// 演習終了ボタン押下時: ExercisePanelを非表示にし、FeedBackPanelを表示
        /// PlayerConnectionPanelに現在の接続図、CorrectConnectionPanelに正解 of 接続図を表示
        /// </summary>
        public void OnFinishButtonClicked()
        {
            if (_feedbackFlowController != null)
            {
                _feedbackFlowController.OpenFeedbackPanel();
                return;
            }

            Debug.Log("[ExercisePanelController] FinishButton pressed - switching to FeedBackPanel");
            
            // FeedBackPanelがまだ見つかっていない場合は再検索
            if (_feedbackPanel == null)
            {
                Debug.Log("[ExercisePanelController] FeedBackPanel not cached, searching again...");
                SetupFeedbackPanelReferences();
            }
            
            Debug.Log($"[ExercisePanelController] _feedbackPanel is {(_feedbackPanel != null ? "found: " + _feedbackPanel.name : "NULL")}");
            
            // FeedBackPanelを表示し、図をレンダリング
            if (_feedbackPanel != null)
            {
                _feedbackPanel.SetActive(true);
                Debug.Log("[ExercisePanelController] FeedBackPanel.SetActive(true) called");

                SetFeedbackPanelStatusText("フィードバックを生成中...");

                if (ExerciseLogger.Instance != null)
                {
                    ExerciseLogger.Instance.EnsureSessionExists();
                }
                
                // FeedBackPanel側のAIFeedbackManagerにフィードバックを自動リクエスト
                var feedbackManager = _feedbackPanel.GetComponentInChildren<AIFeedbackManager>();
                if (feedbackManager == null)
                {
                    feedbackManager = FindFirstObjectByType<AIFeedbackManager>();
                }
                if (feedbackManager != null)
                {
                    feedbackManager.RequestFeedback();
                    Debug.Log("[ExercisePanelController] AI Feedback requested automatically");
                }
                else
                {
                    Debug.LogError("[ExercisePanelController] AIFeedbackManager not found in FeedBackPanel or scene.");
                    SetFeedbackPanelStatusText("エラー: フィードバック機能が見つかりません。");
                }
                
                // FeedBackPanel上のMonoBehaviourを使ってコルーチンを開始
                // （ExercisePanelは非アクティブになるためコルーチンを開始できない）
                var feedbackController = _feedbackPanel.GetComponent<FeedbackPanelController>();
                if (feedbackController != null)
                {
                    feedbackController.StartCoroutine(RenderDiagramsAfterLayout());
                    Debug.Log("[ExercisePanelController] Started diagram rendering coroutine on FeedbackPanelController");
                }
                else
                {
                    // FeedbackPanelControllerがない場合は直接描画を試みる
                    Debug.LogWarning("[ExercisePanelController] FeedbackPanelController not found, rendering immediately");
                    RenderPlayerConnectionDiagram();
                    RenderCorrectConnectionDiagram();
                }
            }
            else
            {
                Debug.LogError("[ExercisePanelController] FeedBackPanel not found! Please check that FeedBackPanel exists in the scene.");
            }
            
            // ExercisePanelを非表示（コルーチン開始後に行う）
            this.gameObject.SetActive(false);
        }

        private void SetFeedbackPanelStatusText(string text)
        {
            if (_feedbackPanel == null)
            {
                return;
            }

            var texts = _feedbackPanel.GetComponentsInChildren<TextMeshProUGUI>(true);
            foreach (var tmp in texts)
            {
                if (tmp != null && tmp.gameObject.name == "FeedbackText")
                {
                    tmp.text = text;
                }
            }
        }
        
        /// <summary>
        /// レイアウト更新後に図を描画するコルーチン
        /// </summary>
        private System.Collections.IEnumerator RenderDiagramsAfterLayout()
        {
            // レイアウトが更新されるまで2フレーム待つ
            yield return null;
            yield return null;
            
            // PlayerConnectionPanelに現在の接続状況を表示
            RenderPlayerConnectionDiagram();
            
            // CorrectConnectionPanelに正解の接続図を表示
            RenderCorrectConnectionDiagram();
            
            Debug.Log("[ExercisePanelController] Diagrams rendered after layout update");
        }
        
        /// <summary>
        /// PlayerConnectionPanelのDiagramDisplayに現在の接続状況を表示
        /// ManualConnectionDiagramコンポーネントがあればそちらを使用
        /// </summary>
        private void RenderPlayerConnectionDiagram()
        {
            if (_playerDiagramDisplay != null && _diagramExporter != null && _exerciseManager != null)
            {
                var uiCurrentConnections = _exerciseManager.GetCurrentConnections();
                string uiPlayerUmlCode = _diagramExporter.GetPlantUMLCode(_exerciseManager.allDevices, uiCurrentConnections);
                if (TryRenderFeedbackDiagramWithUnityUI(_playerDiagramDisplay, uiPlayerUmlCode, "player"))
                {
                    return;
                }
            }

            // PlayerConnectionPanel内のManualConnectionDiagramを探して使用（推奨）
            // 注意: GetComponentInChildren(_feedbackPanel)だと他パネルの非アクティブなコンポーネントが先に見つかる問題があるため、
            // 必ずPlayerConnectionPanel配下から検索する
            Transform playerPanel = FindChildByNameRecursive(_feedbackPanel?.transform, _playerDiagramPanelName);
            var manualDiagram = playerPanel?.GetComponentInChildren<TryAR.PlantUML.ManualConnectionDiagram>(true);
            
            if (manualDiagram != null)
            {
                Debug.Log($"[ExercisePanelController] ManualConnectionDiagram found: {manualDiagram.gameObject.name}, activeInHierarchy={manualDiagram.gameObject.activeInHierarchy}");
                manualDiagram.RefreshDiagram();
                Debug.Log("[ExercisePanelController] ManualConnectionDiagramで現在の接続図を表示しました");
                return;
            }
            else
            {
                Debug.LogWarning($"[ExercisePanelController] ManualConnectionDiagram not found in {_playerDiagramPanelName}");
            }
            
            // フォールバック: 旧式のPlantUMLRenderer使用
            if (_playerDiagramDisplay == null)
            {
                Debug.LogWarning("[ExercisePanelController] PlayerDiagramDisplay not found");
                return;
            }
            
            if (_diagramExporter == null || _exerciseManager == null)
            {
                Debug.LogWarning("[ExercisePanelController] DiagramExporter or ExerciseManager not found");
                return;
            }
            
            var currentConnections = _exerciseManager.GetCurrentConnections();
            string playerUmlCode = _diagramExporter.GetPlantUMLCode(_exerciseManager.allDevices, currentConnections);
            
            if (_diagramRenderer != null)
            {
                _diagramRenderer.RenderDiagramToDisplay(playerUmlCode, _playerDiagramDisplay);
                Debug.Log("[ExercisePanelController] PlayerConnectionPanelに現在の接続図を表示しました(Legacy)");
            }
        }
        
        /// <summary>
        /// CorrectConnectionPanelのDiagramDisplayに正解の接続図を表示
        /// AnswerKeyDiagramコンポーネントがあればそちらを使用
        /// </summary>
        private void RenderCorrectConnectionDiagram()
        {
            if (_correctDiagramDisplay != null &&
                _diagramExporter != null &&
                _exerciseManager != null)
            {
                string correctUmlCodeForUi = _diagramExporter.GetAnswerKeyPlantUMLCode(_exerciseManager.answerKey);
                if (TryRenderFeedbackDiagramWithUnityUI(_correctDiagramDisplay, correctUmlCodeForUi, "correct"))
                {
                    return;
                }
            }
            // CorrectConnectionPanel内のAnswerKeyDiagramを探して使用（推奨）
            // 注意: GetComponentInChildren(_feedbackPanel)だと他パネルのコンポーネントが見つかる可能性があるため、
            // 必ずCorrectConnectionPanel配下から検索する
            Transform correctPanel = FindChildByNameRecursive(_feedbackPanel?.transform, _correctDiagramPanelName);
            var answerDiagram = correctPanel?.GetComponentInChildren<TryAR.PlantUML.AnswerKeyDiagram>(true);
            
            if (answerDiagram != null)
            {
                Debug.Log($"[ExercisePanelController] AnswerKeyDiagram found: {answerDiagram.gameObject.name}, activeInHierarchy={answerDiagram.gameObject.activeInHierarchy}");
                answerDiagram.ShowAnswerKey();
                Debug.Log("[ExercisePanelController] AnswerKeyDiagramで正解の接続図を表示しました");
                return;
            }
            else
            {
                Debug.LogWarning($"[ExercisePanelController] AnswerKeyDiagram not found in {_correctDiagramPanelName}");
            }
            
            // フォールバック: 旧式のPlantUMLRenderer使用
            if (_correctDiagramDisplay == null)
            {
                Debug.LogWarning("[ExercisePanelController] CorrectDiagramDisplay not found");
                return;
            }
            
            if (_diagramExporter == null || _exerciseManager == null)
            {
                Debug.LogWarning("[ExercisePanelController] DiagramExporter or ExerciseManager not found");
                return;
            }
            
            string correctUmlCode = _diagramExporter.GetAnswerKeyPlantUMLCode(_exerciseManager.answerKey);
            
            if (_diagramRenderer != null)
            {
                _diagramRenderer.RenderDiagramToDisplay(correctUmlCode, _correctDiagramDisplay);
                Debug.Log("[ExercisePanelController] CorrectConnectionPanelに正解の接続図を表示しました(Legacy)");
            }
        }
        
        private bool TryRenderFeedbackDiagramWithUnityUI(RawImage display, string umlCode, string diagramName)
        {
            if (display == null || string.IsNullOrWhiteSpace(umlCode))
            {
                return false;
            }

            UnityConnectionDiagramRenderer unityRenderer = display.GetComponent<UnityConnectionDiagramRenderer>();
            if (unityRenderer == null)
            {
                unityRenderer = display.gameObject.AddComponent<UnityConnectionDiagramRenderer>();
            }

            unityRenderer.RenderPlantUML(umlCode);
            Debug.Log($"[ExercisePanelController] Rendered {diagramName} connection diagram with Unity UI from PlantUML.");
            return true;
        }

        /// <summary>
        /// FeedBackPanel内の描画先をセットアップ
        /// </summary>
        private void SetupFeedbackPanelReferences()
        {
            if (_feedbackPanel == null)
            {
                _feedbackPanel = FindInactiveSceneObjectByName(_feedbackPanelName);
            }

            if (_feedbackPanel == null)
            {
                Debug.LogWarning($"[ExercisePanelController] FeedBackPanel '{_feedbackPanelName}' not found");
                return;
            }

            Debug.Log($"[ExercisePanelController] FeedBackPanel found: {_feedbackPanel.name}");

            Transform playerPanel = FindChildByNameRecursive(_feedbackPanel.transform, _playerDiagramPanelName);
            if (playerPanel != null && _playerDiagramDisplay == null)
            {
                Transform diagramDisplay = FindChildByNameRecursive(playerPanel, _diagramDisplayName);
                _playerDiagramDisplay = diagramDisplay != null
                    ? diagramDisplay.GetComponent<RawImage>()
                    : playerPanel.GetComponentInChildren<RawImage>(true);
            }
            else if (playerPanel == null)
            {
                Debug.LogWarning($"[ExercisePanelController] PlayerConnectionPanel '{_playerDiagramPanelName}' not found");
            }

            Transform correctPanel = FindChildByNameRecursive(_feedbackPanel.transform, _correctDiagramPanelName);
            if (correctPanel != null && _correctDiagramDisplay == null)
            {
                Transform diagramDisplay = FindChildByNameRecursive(correctPanel, _diagramDisplayName);
                _correctDiagramDisplay = diagramDisplay != null
                    ? diagramDisplay.GetComponent<RawImage>()
                    : correctPanel.GetComponentInChildren<RawImage>(true);
            }
            else if (correctPanel == null)
            {
                Debug.LogWarning($"[ExercisePanelController] CorrectConnectionPanel '{_correctDiagramPanelName}' not found");
            }
        }
        
        /// <summary>
        /// 再帰的に子要素を名前で検索（非アクティブなオブジェクトも含む）
        /// </summary>
        private Transform FindChildByNameRecursive(Transform parent, string name)
        {
            if (parent == null)
                return null;

            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child.name == name)
                    return child;
            }

            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                Transform result = FindChildByNameRecursive(child, name);
                if (result != null)
                    return result;
            }

            return null;
        }

        private GameObject FindInactiveSceneObjectByName(string objectName)
        {
            foreach (GameObject go in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (go.scene.isLoaded && go.name == objectName)
                {
                    return go;
                }
            }

            return null;
        }

        private void LogMissingSceneReferences()
        {
            if (_problemPanel == null)
                Debug.LogWarning("[ExercisePanelController] ProblemPanel is not assigned.");
            if (_hintFeedbackPanel == null)
                Debug.LogWarning("[ExercisePanelController] Hint panel is not assigned. Configure AIHintPanel on the controller.");
            if (_diagramPanel == null)
                Debug.LogWarning("[ExercisePanelController] ConnectionPanel is not assigned.");
            if (_feedbackPanel == null)
                Debug.LogWarning("[ExercisePanelController] FeedBackPanel is not assigned.");
        }



        #endregion

        #region Public Methods (OnClickイベントから呼び出し可能)

        /// <summary>
        /// 接続図を更新する
        /// ボタンのOnClickイベントに直接登録可能
        /// </summary>
        public void RefreshDiagram()
        {
            ResolveCoreDependencies();

            if (_diagramExporter == null || _exerciseManager == null)
            {
                Debug.LogWarning("[ExercisePanelController] DiagramExporter or ExerciseManager not found");
                return;
            }

            var currentConnections = _exerciseManager.GetCurrentConnections();
            string plantUmlCode = _diagramExporter.GetPlantUMLCode(_exerciseManager.allDevices, currentConnections);

            if (_diagramImage != null && TryRenderFeedbackDiagramWithUnityUI(_diagramImage, plantUmlCode, "current"))
            {
                Debug.Log("[ExercisePanelController] Current diagram refreshed with Unity UI renderer.");
                return;
            }

            if (_diagramRenderer != null)
            {
                if (_diagramImage != null && _diagramRenderer.targetDisplay == null)
                {
                    _diagramRenderer.targetDisplay = _diagramImage;
                }
                _diagramRenderer.RenderDiagram(plantUmlCode);
                Debug.Log("[ExercisePanelController] Diagram refreshed.");
            }
            else
            {
                Debug.LogWarning("[ExercisePanelController] PlantUMLRenderer not found");
            }
        }

        /// <summary>
        /// 正解の接続図を表示する（演習完了時に呼び出される）
        /// ボタンのOnClickイベントに直接登録可能
        /// </summary>
        public void ShowCorrectDiagram()
        {
            ResolveCoreDependencies();

            if (_diagramExporter == null || _exerciseManager == null)
            {
                Debug.LogWarning("[ExercisePanelController] DiagramExporter or ExerciseManager not found");
                return;
            }

            string correctUmlCode = _diagramExporter.GetAnswerKeyPlantUMLCode(_exerciseManager.answerKey);

            if (_diagramImage != null && TryRenderFeedbackDiagramWithUnityUI(_diagramImage, correctUmlCode, "answer"))
            {
                Debug.Log("[ExercisePanelController] Correct diagram displayed with Unity UI renderer.");
                return;
            }

            if (_diagramRenderer != null)
            {
                if (_diagramImage != null && _diagramRenderer.targetDisplay == null)
                {
                    _diagramRenderer.targetDisplay = _diagramImage;
                }
                _diagramRenderer.RenderDiagram(correctUmlCode);
                Debug.Log("[ExercisePanelController] Correct diagram displayed.");
            }
            else
            {
                Debug.LogWarning("[ExercisePanelController] PlantUMLRenderer not found");
            }
        }

        /// <summary>
        /// 演習完了を通知（フィードバック機能を有効化）
        /// ボタンのOnClickイベントに直接登録可能
        /// </summary>
        public void OnExerciseCompleted()
        {
            if (_requestFeedbackButton != null)
            {
                _requestFeedbackButton.interactable = true;
            }

            // FeedbackPanelの表示は演習終了ボタン（OnFinishButtonClicked）でのみ行う
            // ここでは表示しない

            ShowCorrectDiagram();
            Debug.Log("[ExercisePanelController] 演習完了 - フィードバック機能が有効になりました");
        }

        /// <summary>
        /// 現在のシーンをリロードする
        /// ボタンのOnClickイベントに直接登録可能
        /// </summary>
        public void OnReloadSceneButtonClicked()
        {
            Debug.Log("[ExercisePanelController] シーンリロードボタンが押されました");
            
            if (GameSceneManager.Instance != null)
            {
                GameSceneManager.Instance.ReloadCurrentScene();
            }
            else
            {
                // GameSceneManagerがない場合のフォールバック
                var currentSceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                Debug.Log($"[ExercisePanelController] GameSceneManager not found, reloading scene directly: {currentSceneName}");
                UnityEngine.SceneManagement.SceneManager.LoadScene(currentSceneName);
            }
        }

        /// <summary>
        /// フィードバックボタンを有効化
        /// ボタンのOnClickイベントに直接登録可能
        /// </summary>
        public void EnableFeedbackButton()
        {
            if (_requestFeedbackButton != null)
            {
                _requestFeedbackButton.interactable = true;
                Debug.Log("[ExercisePanelController] フィードバックボタンを有効化しました");
            }
        }

        /// <summary>
        /// フィードバックボタンを無効化
        /// ボタンのOnClickイベントに直接登録可能
        /// </summary>
        public void DisableFeedbackButton()
        {
            if (UsesUnifiedFinishButtonForFeedback())
            {
                return;
            }

            if (_requestFeedbackButton != null)
            {
                _requestFeedbackButton.interactable = false;
                Debug.Log("[ExercisePanelController] フィードバックボタンを無効化しました");
            }
        }

        #endregion

        #region Text Setters (OnClickイベントからは使用しにくいが、他スクリプトから呼び出し可能)

        /// <summary>
        /// 課題説明テキストを設定
        /// </summary>
        public void SetProblemText(string text)
        {
            if (_problemText != null)
            {
                _problemText.text = text;
            }
        }

        /// <summary>
        /// ヒントテキストを設定
        /// </summary>
        public void SetHintText(string text)
        {
            if (_hintDisplayText != null)
            {
                _hintDisplayText.text = text;
            }
        }

        /// <summary>
        /// フィードバックテキストを設定
        /// </summary>
        public void SetFeedbackText(string text)
        {
            if (_feedbackDisplayText != null)
            {
                _feedbackDisplayText.text = text;
            }
        }

        #endregion

        #region 実験者操作（ExperimenterPanel から統合）

        // 旧 ExperimenterPanelController が持っていた実験者向け操作系を ExercisePanel に統合したもの。
        // いずれも既存のシングルトン（ExerciseLogger / AIHintManager 等）へ委譲する。
        // 実際の操作用ボタンへの割り当ては別途行う。

        /// <summary>
        /// 参加者IDを設定する（空文字を渡すと自動採番に戻る）。
        /// </summary>
        public void ApplyParticipantId(string participantId)
        {
            var logger = ExerciseLogger.Instance;
            if (logger == null)
            {
                Debug.LogWarning("[ExercisePanelController] ExerciseLogger が見つかりません");
                return;
            }

            logger.SetParticipantId(participantId);
        }

        /// <summary>
        /// ログセッションを開始する。
        /// </summary>
        public void StartLoggingSession()
        {
            var logger = ExerciseLogger.Instance;
            if (logger == null)
            {
                Debug.LogWarning("[ExercisePanelController] ExerciseLogger が見つかりません");
                return;
            }

            if (logger.IsSessionActive)
            {
                Debug.Log("[ExercisePanelController] セッションは既に開始されています");
                return;
            }

            logger.StartSession();
        }

        /// <summary>
        /// ログセッションを終了して保存する。
        /// </summary>
        public void EndLoggingSession()
        {
            var logger = ExerciseLogger.Instance;
            if (logger == null || !logger.IsSessionActive)
            {
                Debug.Log("[ExercisePanelController] アクティブなセッションがありません");
                return;
            }

            logger.EndSession(false);
        }

        /// <summary>
        /// セッションを終了せずにログを中間保存する。
        /// </summary>
        public void SaveLogSnapshot()
        {
            var logger = ExerciseLogger.Instance;
            if (logger == null || logger.CurrentSession == null)
            {
                Debug.Log("[ExercisePanelController] 保存するセッションがありません");
                return;
            }

            logger.SaveCurrentSessionSnapshot();
        }

        /// <summary>
        /// 演習を強制リセットする（リセットをログ→中間保存→シーンリロード）。
        /// </summary>
        public void ForceResetExercise()
        {
            var logger = ExerciseLogger.Instance;
            if (logger != null && logger.IsSessionActive)
            {
                logger.LogReset();
                logger.SaveCurrentSessionSnapshot();
            }

            OnReloadSceneButtonClicked();
        }

        /// <summary>
        /// AIヒント／フィードバックの有効・無効を切り替える（experimentCondition も同期）。
        /// </summary>
        public void ToggleAI()
        {
            AIHintManager.IsAIEnabled = !AIHintManager.IsAIEnabled;

            var logger = ExerciseLogger.Instance;
            if (logger != null)
            {
                logger.SetExperimentCondition(AIHintManager.IsAIEnabled);
            }

            Debug.Log($"[ExercisePanelController] AI: {(AIHintManager.IsAIEnabled ? "ENABLED" : "DISABLED")}");
        }

        /// <summary>
        /// 現在の接続状態を文字列で取得する（実験者確認用）。
        /// </summary>
        public string BuildConnectionStatusText()
        {
            var manager = _exerciseManager != null ? _exerciseManager : FindFirstObjectByType<NetworkExerciseManager>();
            var scanner = FindFirstObjectByType<NetworkConnectionScanner>();
            if (manager == null || scanner == null)
            {
                return "接続状態: 取得不可";
            }

            var scanResult = scanner.ScanAllConnections(manager.allDevices);
            var validator = FindFirstObjectByType<NetworkAnswerValidator>();

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("=== 接続状態 ===");
            sb.AppendLine($"完全接続: {scanResult.fullConnections.Count}本");
            sb.AppendLine($"片側接続: {scanResult.partialConnections.Count}本");
            if (validator != null)
            {
                int correct = validator.CountCorrectConnections(manager.answerKey, scanResult.fullConnections);
                sb.AppendLine($"正解: {correct}/{manager.answerKey.Count}");
            }

            return sb.ToString();
        }

        #endregion

        #region Public Getters

        public TextMeshProUGUI ProblemText => _problemText;
        public TextMeshProUGUI HintDisplayText => _hintDisplayText;
        public TextMeshProUGUI FeedbackDisplayText => _feedbackDisplayText;
        public RawImage DiagramImage => _diagramImage;
        public GameObject ProblemPanel => _problemPanel;
        public GameObject HintFeedbackPanel => _hintFeedbackPanel;
        public GameObject DiagramPanel => _diagramPanel;
        public bool UsesUnifiedFinishButtonForFeedbackFlow => UsesUnifiedFinishButtonForFeedback();

        #endregion
    }
}
