using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using TryAR.Snap;

namespace TryAR.ExerciseManage
{
    /// <summary>
    /// チュートリアルモードコントローラー。
    /// 初回利用者向けに、1本のケーブル接続操作をステップバイステップでガイドする。
    /// 
    /// フロー:
    /// 1. 「ケーブルを掴んでください」→ ケーブルの把持を検出
    /// 2. 「ポートAに差してください」→ 片側のスナップを検出
    /// 3. 「ポートBに差してください」→ もう片側のスナップを検出
    /// 4. 「接続完了！判定ボタンを押してみましょう」→ 判定操作をガイド
    /// 5. 完了メッセージ表示 → 本番演習への遷移
    /// 
    /// 使用方法：
    /// - チュートリアル用のシーンまたは演習シーンのサブ機能として配置
    /// - _targetDeviceA, _targetPortA, _targetDeviceB, _targetPortB でガイド対象の接続を指定
    /// - 本番演習のanswerKeyの最初の1本を使用する場合は autoDetectFirstConnection を true にする
    /// </summary>
    public class TutorialModeController : MonoBehaviour
    {
        #region Tutorial Steps

        private enum TutorialStep
        {
            NotStarted,
            WaitingForGrab,
            WaitingForFirstSnap,
            WaitingForSecondSnap,
            WaitingForCheck,
            Completed
        }

        #endregion

        #region Serialized Fields

        [Header("Tutorial Settings")]
        [Tooltip("本番の answerKey の最初の接続を自動でチュートリアル対象にする")]
        [SerializeField] private bool _autoDetectFirstConnection = true;

        [Header("Target Connection (手動指定)")]
        [SerializeField] private string _targetDeviceA;
        [SerializeField] private string _targetPortA;
        [SerializeField] private string _targetDeviceB;
        [SerializeField] private string _targetPortB;
        [SerializeField] private CableType _targetCableType;

        [Header("UI References")]
        [SerializeField] private TextMeshProUGUI _instructionText;
        [SerializeField] private TextMeshProUGUI _stepIndicatorText;
        [SerializeField] private Button _skipTutorialButton;
        [SerializeField] private Button _startExerciseButton;
        [SerializeField] private GameObject _tutorialPanel;
        [SerializeField] private GameObject _highlightIndicator;

        [Header("Messages")]
        [SerializeField] private string _welcomeMessage = "ネットワーク構築の練習をしましょう！\nまずは1本のケーブル接続を体験します。";
        [SerializeField] private string _grabMessage = "テーブルの上にあるケーブルを掴んでみましょう。\n手を近づけてグリップボタンを押します。";
        [SerializeField] private string _firstSnapMessage = "{deviceA} の {portA} ポートにケーブルの端を差し込んでください。\nポートに近づけると自動的にスナップします。";
        [SerializeField] private string _secondSnapMessage = "もう片方の端を {deviceB} の {portB} ポートに差し込んでください。";
        [SerializeField] private string _checkMessage = "接続できました！\n画面の「判定」ボタンを押して、正しいか確認してみましょう。";
        [SerializeField] private string _completedMessage = "よくできました！\nこれでケーブルの接続方法がわかりましたね。\n本番の演習に進みましょう。";

        [Header("Timing")]
        [SerializeField] private float _messageDelay = 0.5f;
        [SerializeField] private float _completionDelay = 2.0f;

        [Header("Dependencies (Auto-resolved)")]
        [SerializeField] private NetworkExerciseManager _exerciseManager;

        #endregion

        #region Private Fields

        private TutorialStep _currentStep = TutorialStep.NotStarted;
        private bool _isTutorialActive;
        private int _previousFullConnectionCount;
        private int _previousPartialConnectionCount;

        #endregion

        #region Public Properties

        /// <summary>
        /// チュートリアルが現在進行中かどうか
        /// </summary>
        public bool IsTutorialActive => _isTutorialActive;

        /// <summary>
        /// チュートリアルが完了したかどうか
        /// </summary>
        public bool IsTutorialCompleted => _currentStep == TutorialStep.Completed;

        #endregion

        #region Unity Lifecycle

        private void Start()
        {
            ResolveDependencies();
            SetupButtonListeners();

            if (_startExerciseButton != null)
            {
                _startExerciseButton.gameObject.SetActive(false);
            }

            // StartMenu からチュートリアルが要求されていた場合、自動開始
            if (StartMenuController.TutorialRequested)
            {
                StartMenuController.TutorialRequested = false;
                StartTutorial();
            }
            else if (_tutorialPanel != null)
            {
                _tutorialPanel.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            SnapZoneManager.OnConnectionChanged -= OnTutorialConnectionChanged;
            RemoveButtonListeners();
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// チュートリアルを開始
        /// </summary>
        public void StartTutorial()
        {
            if (_isTutorialActive)
            {
                Debug.Log("[TutorialMode] Tutorial is already active");
                return;
            }

            ResolveDependencies();
            StopAllCoroutines();

            if (_autoDetectFirstConnection && _exerciseManager != null)
            {
                DetectFirstConnection();
            }

            _isTutorialActive = true;
            _currentStep = TutorialStep.NotStarted;

            // 接続変更イベントを購読
            SnapZoneManager.OnConnectionChanged -= OnTutorialConnectionChanged;
            SnapZoneManager.OnConnectionChanged += OnTutorialConnectionChanged;

            // 現在の接続状態を記録
            UpdateConnectionCounts();

            if (_tutorialPanel != null)
            {
                _tutorialPanel.SetActive(true);
            }

            if (_skipTutorialButton != null)
            {
                _skipTutorialButton.gameObject.SetActive(true);
            }

            if (_startExerciseButton != null)
            {
                _startExerciseButton.gameObject.SetActive(false);
            }

            // ウェルカムメッセージ → 最初のステップ
            ShowInstruction(_welcomeMessage);
            StartCoroutine(AdvanceToStepAfterDelay(TutorialStep.WaitingForGrab, 3.0f));

            Debug.Log("[TutorialMode] Tutorial started");
        }

        /// <summary>
        /// チュートリアルをスキップして本番演習へ
        /// </summary>
        public void SkipTutorial()
        {
            StopAllCoroutines();
            _isTutorialActive = false;
            _currentStep = TutorialStep.Completed;
            SnapZoneManager.OnConnectionChanged -= OnTutorialConnectionChanged;

            if (_tutorialPanel != null)
            {
                _tutorialPanel.SetActive(false);
            }

            Debug.Log("[TutorialMode] Tutorial skipped");
        }

        /// <summary>
        /// チュートリアル完了後に本番演習を開始
        /// </summary>
        public void StartMainExercise()
        {
            SkipTutorial();

            // シーンをリロードして本番モードで開始
            if (GameSceneManager.Instance != null)
            {
                GameSceneManager.Instance.ReloadCurrentScene();
            }
            else
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(
                    UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            }
        }

        #endregion

        #region Tutorial Flow

        private void OnTutorialConnectionChanged()
        {
            if (!_isTutorialActive)
            {
                return;
            }

            ResolveDependencies();

            if (_exerciseManager == null)
            {
                return;
            }

            var scanner = _exerciseManager.GetComponent<NetworkConnectionScanner>();
            if (scanner == null)
            {
                return;
            }

            var scanResult = scanner.ScanAllConnections(_exerciseManager.allDevices);
            int currentFull = scanResult.fullConnections.Count;
            int currentPartial = scanResult.partialConnections.Count;

            switch (_currentStep)
            {
                case TutorialStep.WaitingForGrab:
                    if (currentFull > _previousFullConnectionCount)
                    {
                        AdvanceToStep(TutorialStep.WaitingForCheck);
                    }
                    else if (currentPartial > _previousPartialConnectionCount)
                    {
                        AdvanceToStep(TutorialStep.WaitingForSecondSnap);
                    }
                    break;

                case TutorialStep.WaitingForFirstSnap:
                    if (currentPartial > _previousPartialConnectionCount)
                    {
                        // 片側がスナップした
                        AdvanceToStep(TutorialStep.WaitingForSecondSnap);
                    }
                    else if (currentFull > _previousFullConnectionCount)
                    {
                        // 両側が一度にスナップした（稀）
                        AdvanceToStep(TutorialStep.WaitingForCheck);
                    }
                    break;

                case TutorialStep.WaitingForSecondSnap:
                    if (currentFull > _previousFullConnectionCount)
                    {
                        // 両端が接続された
                        AdvanceToStep(TutorialStep.WaitingForCheck);
                    }
                    break;
            }

            _previousFullConnectionCount = currentFull;
            _previousPartialConnectionCount = currentPartial;
        }

        private void AdvanceToStep(TutorialStep step)
        {
            if (step <= _currentStep && _currentStep != TutorialStep.NotStarted)
            {
                return;
            }

            _currentStep = step;

            switch (step)
            {
                case TutorialStep.WaitingForGrab:
                    ShowInstruction(_grabMessage);
                    UpdateStepIndicator("ステップ 1/4: ケーブルを掴む");
                    StartCoroutine(AdvanceToStepAfterDelay(TutorialStep.WaitingForFirstSnap, _messageDelay));
                    break;

                case TutorialStep.WaitingForFirstSnap:
                    string firstMsg = _firstSnapMessage
                        .Replace("{deviceA}", _targetDeviceA)
                        .Replace("{portA}", _targetPortA);
                    ShowInstruction(firstMsg);
                    UpdateStepIndicator("ステップ 2/4: 片側を接続");
                    break;

                case TutorialStep.WaitingForSecondSnap:
                    string secondMsg = _secondSnapMessage
                        .Replace("{deviceB}", _targetDeviceB)
                        .Replace("{portB}", _targetPortB);
                    ShowInstruction(secondMsg);
                    UpdateStepIndicator("ステップ 3/4: もう片側を接続");
                    break;

                case TutorialStep.WaitingForCheck:
                    ShowInstruction(_checkMessage);
                    UpdateStepIndicator("ステップ 4/4: 判定する");
                    // 判定ボタンが押されたことを検出するには、
                    // ExerciseLogger の totalCheckAttempts を監視する
                    StartCoroutine(WaitForCheckAttempt());
                    break;

                case TutorialStep.Completed:
                    CompleteTutorial();
                    break;
            }

            Debug.Log($"[TutorialMode] Advanced to step: {step}");
        }

        private IEnumerator AdvanceToStepAfterDelay(TutorialStep step, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (!_isTutorialActive)
            {
                yield break;
            }

            AdvanceToStep(step);
        }

        private IEnumerator WaitForCheckAttempt()
        {
            ExerciseLogger logger = ExerciseLogger.Instance;
            int initialChecks = 0;

            if (logger != null && logger.CurrentSession != null)
            {
                initialChecks = logger.CurrentSession.totalCheckAttempts;
            }

            while (_currentStep == TutorialStep.WaitingForCheck && _isTutorialActive)
            {
                if (logger != null && logger.CurrentSession != null &&
                    logger.CurrentSession.totalCheckAttempts > initialChecks)
                {
                    AdvanceToStep(TutorialStep.Completed);
                    yield break;
                }

                yield return new WaitForSeconds(0.5f);
            }
        }

        private void CompleteTutorial()
        {
            _currentStep = TutorialStep.Completed;
            ShowInstruction(_completedMessage);
            UpdateStepIndicator("チュートリアル完了！");

            // スキップボタンを非表示にし、本番開始ボタンを表示
            if (_skipTutorialButton != null)
            {
                _skipTutorialButton.gameObject.SetActive(false);
            }

            if (_startExerciseButton != null)
            {
                _startExerciseButton.gameObject.SetActive(true);
            }

            _isTutorialActive = false;
            SnapZoneManager.OnConnectionChanged -= OnTutorialConnectionChanged;

            Debug.Log("[TutorialMode] Tutorial completed!");
        }

        #endregion

        #region Helper Methods

        private void DetectFirstConnection()
        {
            if (_exerciseManager == null || _exerciseManager.answerKey == null ||
                _exerciseManager.answerKey.Count == 0)
            {
                Debug.LogWarning("[TutorialMode] Cannot auto-detect: answerKey is empty");
                return;
            }

            var firstAnswer = _exerciseManager.answerKey[0];
            _targetDeviceA = firstAnswer.device1.ToString();
            _targetPortA = firstAnswer.port1.ToString();
            _targetDeviceB = firstAnswer.device2.ToString();
            _targetPortB = firstAnswer.port2.ToString();
            _targetCableType = firstAnswer.cableType;

            Debug.Log($"[TutorialMode] Auto-detected first connection: {_targetDeviceA}:{_targetPortA} ↔ {_targetDeviceB}:{_targetPortB} ({_targetCableType})");
        }

        private void UpdateConnectionCounts()
        {
            if (_exerciseManager == null)
            {
                return;
            }

            var scanner = _exerciseManager.GetComponent<NetworkConnectionScanner>();
            if (scanner == null)
            {
                return;
            }

            var scanResult = scanner.ScanAllConnections(_exerciseManager.allDevices);
            _previousFullConnectionCount = scanResult.fullConnections.Count;
            _previousPartialConnectionCount = scanResult.partialConnections.Count;
        }

        private void ShowInstruction(string message)
        {
            if (_instructionText != null)
            {
                _instructionText.text = message;
            }
        }

        private void UpdateStepIndicator(string text)
        {
            if (_stepIndicatorText != null)
            {
                _stepIndicatorText.text = text;
            }
        }

        private void ResolveDependencies()
        {
            if (_exerciseManager == null)
            {
                _exerciseManager = FindFirstObjectByType<NetworkExerciseManager>();
            }
        }

        private void SetupButtonListeners()
        {
            if (_skipTutorialButton != null)
            {
                _skipTutorialButton.onClick.AddListener(SkipTutorial);
            }

            if (_startExerciseButton != null)
            {
                _startExerciseButton.onClick.AddListener(StartMainExercise);
            }
        }

        private void RemoveButtonListeners()
        {
            if (_skipTutorialButton != null)
            {
                _skipTutorialButton.onClick.RemoveListener(SkipTutorial);
            }

            if (_startExerciseButton != null)
            {
                _startExerciseButton.onClick.RemoveListener(StartMainExercise);
            }
        }

        #endregion
    }
}
