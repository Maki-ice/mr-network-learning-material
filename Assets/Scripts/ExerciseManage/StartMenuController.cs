using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

namespace TryAR.ExerciseManage
{
    /// <summary>
    /// スタート画面のUI制御を行うコントローラー。
    /// スタートパネルとシナリオ選択パネルの切り替え、
    /// ボタンイベントのハンドリングを担当。
    /// </summary>
    public class StartMenuController : MonoBehaviour
    {
        #region Serialized Fields
        [Header("パネル参照")]
        [SerializeField] private GameObject _startPanel;
        [SerializeField] private GameObject _scenarioSelectPanel;

        [Header("シナリオ選択パネル - コンテンツ")]
        [SerializeField] private Transform _scenarioListContainer;
        [SerializeField] private GameObject _scenarioItemPrefab;

        [Header("シナリオデータ")]
        [SerializeField] private List<ScenarioData> _scenarios = new List<ScenarioData>();

        [Header("テキスト参照 (オプション)")]
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _descriptionText;
        [SerializeField] private TMP_Text _participantIdText;

        [Header("Tutorial")]
        [SerializeField] private bool _launchTutorialBeforeExercise = false;
        #endregion

        #region Private Fields
        private readonly List<GameObject> _spawnedScenarioItems = new List<GameObject>();
        private ScenarioData _selectedScenario;
        private GameObject _selectedScenarioItem;
        
        /// <summary>
        /// チュートリアルが要求されたかどうかのフラグ
        /// </summary>
        public static bool TutorialRequested { get; set; }
        #endregion



        #region Unity Lifecycle
        private void Start()
        {
            InitializeUI();
            ShowStartPanel();
        }
        #endregion

        #region Initialization
        private void InitializeUI()
        {
            // 初期状態ではスタートパネルを表示
            if (_startPanel != null) _startPanel.SetActive(true);
            if (_scenarioSelectPanel != null) _scenarioSelectPanel.SetActive(false);
        }
        #endregion

        #region Panel Navigation
        /// <summary>
        /// スタートパネルを表示
        /// </summary>
        public void ShowStartPanel()
        {
            if (_startPanel != null) _startPanel.SetActive(true);
            if (_scenarioSelectPanel != null) _scenarioSelectPanel.SetActive(false);

            UpdateTitleText("ネットワーク構築学習システム");
            UpdateDescriptionText("モードを選択してください");
            UpdateParticipantIdText();

            Debug.Log("[StartMenuController] Showing Start Panel");
        }

        /// <summary>
        /// シナリオ選択パネルを表示
        /// </summary>
        public void ShowScenarioPanel()
        {
            if (_startPanel != null) _startPanel.SetActive(false);
            if (_scenarioSelectPanel != null) _scenarioSelectPanel.SetActive(true);

            UpdateTitleText("シナリオを選択");
            
            // ユーザー番号を表示
            string participantInfo = "";
            if (ExerciseLogger.Instance != null)
            {
                participantInfo = $"ユーザー番号: {ExerciseLogger.Instance.NextParticipantId}\n";
            }
            UpdateDescriptionText($"{participantInfo}学習するシナリオを選んでください");

            // 選択状態をリセット
            _selectedScenario = null;
            _selectedScenarioItem = null;
            UpdateConfirmButtonState();

            PopulateScenarioList();

            // シナリオが1つしかない場合は自動選択
            if (_scenarios != null && _scenarios.Count == 1)
            {
                _selectedScenario = _scenarios[0];
                UpdateConfirmButtonState();
                Debug.Log($"[StartMenuController] Auto-selected single scenario: {_selectedScenario.ScenarioName}");
            }

            Debug.Log("[StartMenuController] Showing Scenario Select Panel");
        }
        #endregion

        #region Button Event Handlers
        /// <summary>
        /// NW構築演習モードボタンがクリックされた時
        /// </summary>
        public void OnExerciseModeClicked()
        {
            Debug.Log("[StartMenuController] Exercise Mode clicked; launching exercise directly");
            OnConfirmClicked();
        }

        public void OnSetAExerciseClicked()
        {
            StartExerciseWithMarkerSet(MarkerSet.SetA);
        }

        public void OnSetBExerciseClicked()
        {
            StartExerciseWithMarkerSet(MarkerSet.SetB);
        }

        private void StartExerciseWithMarkerSet(MarkerSet markerSet)
        {
            GameSceneManager sceneManager = GameSceneManager.Instance;
            if (sceneManager == null)
            {
                Debug.LogWarning("[StartMenuController] GameSceneManager not found!");
                return;
            }

            sceneManager.SelectMarkerSet(markerSet);
            OnConfirmClicked();
        }

        /// <summary>
        /// NW機器学習モードボタンがクリックされた時
        /// </summary>
        public void OnStudyModeClicked()
        {
            Debug.Log("[StartMenuController] Study Mode clicked");

            if (GameSceneManager.Instance != null)
            {
                GameSceneManager.Instance.LoadNWStudyScene();
            }
            else
            {
                Debug.LogWarning("[StartMenuController] GameSceneManager not found!");
            }
        }

        /// <summary>
        /// スタートへ戻るボタンがクリックされた時
        /// </summary>
        public void OnBackToStartClicked()
        {
            Debug.Log("[StartMenuController] Back to Start clicked");
            ShowStartPanel();
        }

        /// <summary>
        /// 決定ボタンがクリックされた時
        /// </summary>
        public void OnConfirmClicked()
        {
            // シナリオが選択されていない場合、最初のシナリオを自動選択
            if (_selectedScenario == null)
            {
                Debug.LogWarning("[StartMenuController] No scenario selected! Attempting to select first scenario...");
                if (_scenarios != null && _scenarios.Count > 0)
                {
                    _selectedScenario = _scenarios[0];
                    Debug.Log($"[StartMenuController] Auto-selected first scenario: {_selectedScenario.ScenarioName}");
                }
                else
                {
                    Debug.LogError("[StartMenuController] No scenarios available!");
                    return;
                }
            }

            Debug.Log($"[StartMenuController] Confirming scenario: {_selectedScenario.ScenarioName}");

            if (GameSceneManager.Instance != null)
            {
                if (_launchTutorialBeforeExercise)
                {
                    GameSceneManager.Instance.LoadTutorialScene(_selectedScenario);
                }
                else
                {
                    GameSceneManager.Instance.LoadExerciseScene(_selectedScenario);
                }
            }
            else
            {
                Debug.LogWarning("[StartMenuController] GameSceneManager not found!");
            }
        }

        /// <summary>
        /// Requests the existing in-exercise tutorial and loads the exercise scene directly.
        /// </summary>
        public void OnTutorialClicked()
        {
            TutorialRequested = true;
            bool launchTutorialBeforeExercise = _launchTutorialBeforeExercise;
            _launchTutorialBeforeExercise = false;

            try
            {
                OnConfirmClicked();
            }
            finally
            {
                _launchTutorialBeforeExercise = launchTutorialBeforeExercise;
            }
        }



        /// <summary>
        /// シナリオが選択された時（選択状態を保持、遷移はしない）
        /// </summary>
        public void OnScenarioSelected(ScenarioData scenario, GameObject scenarioItem = null)
        {
            if (scenario == null)
            {
                Debug.LogError("[StartMenuController] Selected scenario is null!");
                return;
            }

            // 前の選択を解除
            if (_selectedScenarioItem != null)
            {
                SetScenarioItemSelected(_selectedScenarioItem, false);
            }

            // 新しい選択を設定
            _selectedScenario = scenario;
            _selectedScenarioItem = scenarioItem;

            // 選択状態を視覚的に更新
            if (_selectedScenarioItem != null)
            {
                SetScenarioItemSelected(_selectedScenarioItem, true);
            }

            // 決定ボタンを有効化
            UpdateConfirmButtonState();

            Debug.Log($"[StartMenuController] Scenario selected: {scenario.ScenarioName}, _selectedScenario is now: {_selectedScenario?.ScenarioName}");
        }

        /// <summary>
        /// シナリオがIDで選択された時
        /// </summary>
        public void OnScenarioSelected(int scenarioId)
        {
            if (scenarioId >= 0 && scenarioId < _scenarios.Count)
            {
                OnScenarioSelected(_scenarios[scenarioId], null);
            }
            else
            {
                Debug.LogError($"[StartMenuController] Invalid scenario ID: {scenarioId}");
            }
        }

        /// <summary>
        /// シナリオアイテムの選択状態を視覚的に更新
        /// </summary>
        private void SetScenarioItemSelected(GameObject item, bool selected)
        {
            if (item == null) return;

            // Buttonのカラーを変更（選択状態を示す）
            var button = item.GetComponent<Button>();
            if (button != null)
            {
                var colors = button.colors;
                colors.normalColor = selected ? new Color(0.3f, 0.6f, 1f, 1f) : Color.white;
                button.colors = colors;
            }

            // または、子オブジェクトの背景色を変更
            var image = item.GetComponent<Image>();
            if (image != null)
            {
                image.color = selected ? new Color(0.3f, 0.6f, 1f, 0.5f) : Color.white;
            }
        }

        /// <summary>
        /// 決定ボタンの状態を更新
        /// 注意: ボタンのinteractable状態はInspector側で管理するか、
        /// ボタンを参照として保持する必要があります
        /// </summary>
        private void UpdateConfirmButtonState()
        {
            bool hasSelection = _selectedScenario != null;
            Debug.Log($"[StartMenuController] UpdateConfirmButtonState - hasSelection: {hasSelection}");
        }
        #endregion

        #region Scenario List Management
        /// <summary>
        /// シナリオリストを生成
        /// </summary>
        private void PopulateScenarioList()
        {
            // 既存アイテムをクリア
            ClearScenarioList();

            if (_scenarioListContainer == null || _scenarioItemPrefab == null)
            {
                Debug.LogWarning("[StartMenuController] Scenario list container or prefab not set.");
                return;
            }

            foreach (var scenario in _scenarios)
            {
                var item = Instantiate(_scenarioItemPrefab, _scenarioListContainer);
                _spawnedScenarioItems.Add(item);

                // シナリオアイテムの設定
                SetupScenarioItem(item, scenario);
            }

            Debug.Log($"[StartMenuController] Populated {_scenarios.Count} scenarios");
        }

        /// <summary>
        /// シナリオアイテムを設定
        /// </summary>
        private void SetupScenarioItem(GameObject item, ScenarioData scenario)
        {
            Debug.Log($"[StartMenuController] SetupScenarioItem - Setting up item for scenario: {scenario.ScenarioName}");

            // 名前テキストを設定
            var nameText = item.GetComponentInChildren<TMP_Text>();
            if (nameText != null)
            {
                nameText.text = $"{scenario.ScenarioName}\n<size=80%>{scenario.DifficultyText} / 機器数: {scenario.DeviceCount}</size>";
                Debug.Log($"[StartMenuController] SetupScenarioItem - Text set successfully");
            }
            else
            {
                Debug.LogWarning($"[StartMenuController] SetupScenarioItem - TMP_Text not found in item!");
            }

            // まずToggleを探す（Meta XR UISet用）
            var toggle = item.GetComponent<Toggle>();
            if (toggle != null)
            {
                // ローカル変数にキャプチャ
                var capturedScenario = scenario;
                var capturedItem = item;
                toggle.onValueChanged.AddListener((isOn) => {
                    if (isOn)
                    {
                        Debug.Log($"[StartMenuController] Scenario toggle selected: {capturedScenario.ScenarioName}");
                        OnScenarioSelected(capturedScenario, capturedItem);
                    }
                });
                Debug.Log($"[StartMenuController] SetupScenarioItem - Toggle found and listener added");
            }
            else
            {
                // Toggleがなければ、Buttonを探す（通常のUI用）
                var button = item.GetComponent<Button>();
                if (button != null)
                {
                    var capturedScenario = scenario;
                    var capturedItem = item;
                    button.onClick.AddListener(() => {
                        Debug.Log($"[StartMenuController] Scenario button clicked: {capturedScenario.ScenarioName}");
                        OnScenarioSelected(capturedScenario, capturedItem);
                    });
                    Debug.Log($"[StartMenuController] SetupScenarioItem - Button found and listener added");
                }
                else
                {
                    Debug.LogError($"[StartMenuController] SetupScenarioItem - Neither Toggle nor Button component found on item!");
                }
            }

            // サムネイルを設定（あれば）
            if (scenario.Thumbnail != null)
            {
                var image = item.transform.Find("Thumbnail")?.GetComponent<Image>();
                if (image != null)
                {
                    image.sprite = scenario.Thumbnail;
                }
            }
        }

        /// <summary>
        /// シナリオリストをクリア
        /// </summary>
        private void ClearScenarioList()
        {
            foreach (var item in _spawnedScenarioItems)
            {
                if (item != null)
                {
                    Destroy(item);
                }
            }
            _spawnedScenarioItems.Clear();
        }
        #endregion

        #region UI Text Updates
        private void UpdateTitleText(string text)
        {
            if (_titleText != null)
            {
                _titleText.text = text;
            }
        }

        private void UpdateDescriptionText(string text)
        {
            if (_descriptionText != null)
            {
                _descriptionText.text = text;
            }
        }

        private void UpdateParticipantIdText()
        {
            if (_participantIdText != null && ExerciseLogger.Instance != null)
            {
                _participantIdText.text = $"ID:{ExerciseLogger.Instance.NextParticipantId}";
            }
        }
        #endregion

        #region Public Accessors
        /// <summary>
        /// シナリオリストを取得
        /// </summary>
        public List<ScenarioData> Scenarios => _scenarios;

        /// <summary>
        /// シナリオを追加
        /// </summary>
        public void AddScenario(ScenarioData scenario)
        {
            if (scenario != null && !_scenarios.Contains(scenario))
            {
                _scenarios.Add(scenario);
            }
        }
        #endregion
    }
}
