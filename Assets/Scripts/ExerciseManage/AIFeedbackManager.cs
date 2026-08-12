using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using TryAR.PlantUML;

namespace TryAR.ExerciseManage
{
    /// <summary>
    /// 演習終了時にAIフィードバックを生成するマネージャー
    /// ExerciseLoggerのセッションデータを活用してフィードバックを構築
    /// </summary>
    public class AIFeedbackManager : BaseLLMManager
    {
        private bool _isInitialized;
        #region Serialized Fields

        [Header("Dependencies (Auto-resolved if null)")]
        [SerializeField] private NetworkExerciseManager _exerciseManager;
        [SerializeField] private NetworkDiagramExporter _diagramExporter;

        [Header("UI References")]
        [SerializeField] private TextMeshProUGUI _feedbackDisplayText;
        [SerializeField] private Button _requestFeedbackButton;
        [SerializeField] private GameObject _loadingIndicator;

        [Header("Prompt Settings")]
        [Tooltip("フィードバック用システムプロンプトファイル名")]
        [SerializeField] private string _feedbackSystemPromptFileName = "feedback_system_prompt.txt";

        // Fallback Prompt
        [HideInInspector]
        [TextArea(5, 15)]
        [SerializeField] private string _fallbackSystemPrompt = @"あなたは、情報初学者向けネットワーク構築演習の振り返り支援者です。

入力欄の確定事実だけを根拠にし、入力にない成功、誤り、心理状態、理解度を推測しないでください。内部の分類名、評価グレード、点数、ログ、分析処理には言及しないでください。

次の3項目を、この順番で出力してください。
【できたこと】実際に確認された達成を1つ具体的に示してください。
【振り返り】最も重要な対象を1つ扱い、正しい知識を初心者向けに説明してください。
【今後の学習】次回の演習操作ではなく、学習全体に役立つ復習テーマ、学習方法、到達目標を示してください。

全体を250〜350文字程度にし、指定された3項目以外の見出しや前置きを出力しないでください。";

        #endregion

        #region Protected Override

        protected override string Tag => "[AIFeedbackManager]";

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            EnsureInitialized();
        }

        private void AutoCorrectTextReference()
        {
            if (_feedbackDisplayText == null)
            {
                _feedbackDisplayText = GetComponentInChildren<TextMeshProUGUI>(true);
            }

            if (_feedbackDisplayText != null && _feedbackDisplayText.transform.parent != null)
            {
                var parent = _feedbackDisplayText.transform.parent;
                var allTexts = parent.GetComponentsInChildren<TextMeshProUGUI>(true);
                if (allTexts.Length >= 2)
                {
                    bool isLikelyTitle = _feedbackDisplayText.gameObject.name.ToLower().Contains("title");
                    if (!isLikelyTitle)
                    {
                        foreach (var t in allTexts)
                        {
                            if (t != _feedbackDisplayText && t.fontSize < _feedbackDisplayText.fontSize)
                            {
                                isLikelyTitle = true; break;
                            }
                        }
                    }
                    if (isLikelyTitle)
                    {
                        foreach (var t in allTexts)
                        {
                            if (t != _feedbackDisplayText && (!t.gameObject.name.ToLower().Contains("title") || t.fontSize < _feedbackDisplayText.fontSize))
                            {
                                _feedbackDisplayText = t;
                                break;
                            }
                        }
                    }
                }
            }
        }

        private void Start()
        {
            AutoCorrectTextReference();
            LoadSystemPrompt(_feedbackSystemPromptFileName, _fallbackSystemPrompt);
            SetupButtonListeners();

            if (_loadingIndicator != null)
            {
                _loadingIndicator.SetActive(false);
            }

            // 依存関係の自動取得
            if (_exerciseManager == null)
                _exerciseManager = FindFirstObjectByType<NetworkExerciseManager>();
            
            if (_diagramExporter == null)
                _diagramExporter = FindFirstObjectByType<NetworkDiagramExporter>();
        }

        private void OnDestroy()
        {
            RemoveButtonListeners();
        }

        #endregion

        #region Button Listeners

        private bool UsesDedicatedFeedbackButton()
        {
            // FinishButton での画面遷移とフィードバック生成は
            // ExercisePanelController がまとめて制御する。
            return _requestFeedbackButton != null && _requestFeedbackButton.gameObject.name != "FinishButton";
        }

        private void SetupButtonListeners()
        {
            if (UsesDedicatedFeedbackButton())
            {
                _requestFeedbackButton.onClick.RemoveListener(RequestFeedback);
                _requestFeedbackButton.onClick.AddListener(RequestFeedback);
            }
        }

        private void RemoveButtonListeners()
        {
            if (UsesDedicatedFeedbackButton())
                _requestFeedbackButton.onClick.RemoveListener(RequestFeedback);
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// フィードバックボタン押下時に呼ばれるメソッド
        /// </summary>
        public void RequestFeedback()
        {
            EnsureInitialized();
            // AI無効時はメッセージを表示して終了
            if (!CheckAIEnabled())
            {
                DisplayLogAndMaybeEndCompletedSession("AIアシスタントは現在無効になっています。");
                return;
            }

            if (IsCurrentlyRequesting())
            {
                return;
            }

            if (ExerciseLogger.Instance == null || ExerciseLogger.Instance.CurrentSession == null)
            {
                DisplayFeedback("エラー: 演習セッションデータが見つかりません。\n演習を開始してから再度お試しください。");
                return;
            }

            StartCoroutine(RequestFeedbackCoroutine());
        }

        #endregion

        private void EnsureInitialized()
        {
            if (_isInitialized)
            {
                return;
            }

            AutoCorrectTextReference();
            LoadSystemPrompt(_feedbackSystemPromptFileName, _fallbackSystemPrompt);

            if (_loadingIndicator != null)
            {
                _loadingIndicator.SetActive(false);
            }

            if (_exerciseManager == null)
                _exerciseManager = FindFirstObjectByType<NetworkExerciseManager>();

            if (_diagramExporter == null)
                _diagramExporter = FindFirstObjectByType<NetworkDiagramExporter>();

            _isInitialized = true;
        }

        #region Private Methods

        private IEnumerator RequestFeedbackCoroutine()
        {
            _isRequesting = true;

            SetFeedbackLoadingState(true);
            DisplayFeedback("フィードバックを生成中...");

            // 現在の接続状態を取得
            var currentConnections = _exerciseManager?.GetCurrentConnections();
            
            // PlantUMLコードを生成
            string currentUML = "";
            string answerUML = "";
            if (_diagramExporter != null && _exerciseManager != null)
            {
                currentUML = _diagramExporter.GetPlantUMLCode(_exerciseManager.allDevices, currentConnections);
                answerUML = _diagramExporter.GetAnswerKeyPlantUMLCode(_exerciseManager.answerKey);
            }

            // 操作ログから確定事実を抽出し、LLMには文章化だけを任せる
            AIFeedbackEvidence evidence = AIFeedbackEvidenceBuilder.Build(
                ExerciseLogger.Instance.CurrentSession);
            string prompt = BuildFeedbackPrompt(currentUML, answerUML, evidence);
            Debug.Log($"{Tag} プロンプト構築完了:\n{prompt}");

            // APIリクエスト送信
            yield return SendLLMRequestAsync(prompt, 512, 0.3f,
                (response) => {
                    DisplayLogAndMaybeEndCompletedSession(response, prompt, currentConnections, currentUML, answerUML);
                },
                (error) => DisplayLogAndMaybeEndCompletedSession(error, prompt, currentConnections, currentUML, answerUML)
            );

            SetFeedbackLoadingState(false);
            _isRequesting = false;
        }

        private void DisplayLogAndMaybeEndCompletedSession(
            string displayedText,
            string prompt = "",
            List<NetworkExerciseManager.CurrentConnection> currentConnections = null,
            string currentUML = "",
            string answerUML = "")
        {
            DisplayFeedback(displayedText);

            var logger = ExerciseLogger.Instance;
            if (logger == null || logger.CurrentSession == null || !logger.IsSessionActive)
            {
                return;
            }

            bool shouldEndSession = logger.CurrentSession.isCompleted;
            logger.LogFeedback(prompt, displayedText, currentConnections, currentUML, answerUML);

            if (shouldEndSession)
            {
                logger.EndSession(true);
            }
        }

        private string BuildFeedbackPrompt(
            string currentUML,
            string answerUML,
            AIFeedbackEvidence evidence)
        {
            StringBuilder sb = new StringBuilder();
            var session = ExerciseLogger.Instance.CurrentSession;
            evidence = evidence ?? AIFeedbackEvidenceBuilder.Build(session);

            sb.AppendLine("## 確定事実");
            sb.AppendLine();
            sb.AppendLine("### 演習結果");
            sb.AppendLine($"- 完了状態: {(session.isCompleted ? "完了" : "未完了")}");
            sb.AppendLine($"- 正しい接続数: {session.correctConnectionCount}/{session.totalRequiredConnections}");
            sb.AppendLine($"- 所要時間: {LLMApiHelper.FormatTime(session.totalDurationSeconds)}");
            sb.AppendLine();

            sb.AppendLine("### できたことの候補");
            sb.AppendLine($"- {evidence.ConfirmedAchievement}");
            sb.AppendLine();

            sb.AppendLine("### 最重要の振り返り対象");
            sb.AppendLine($"- 対象: {ValueOrDefault(evidence.ReflectionTarget, "特定の誤りは確認されていません")}");
            sb.AppendLine($"- 実際に確認された事実: {ValueOrDefault(evidence.ObservedFact, "誤接続の記録はありません")}");
            sb.AppendLine($"- 正しい知識: {ValueOrDefault(evidence.CorrectKnowledge, "完成した接続について、機器の役割と信号の流れを確認します")}");
            sb.AppendLine($"- MR操作上の失敗の可能性: {(evidence.MayBeOperationDifficulty ? "あり" : "確認されていません")}");
            sb.AppendLine();

            sb.AppendLine("### 今後の学習");
            sb.AppendLine($"- 復習テーマ: {ValueOrDefault(evidence.LearningTheme, "機器の役割と信号の流れ")}");
            sb.AppendLine($"- 推奨する学習方法: {ValueOrDefault(evidence.StudyMethod, "完成した接続を信号の流れ順に図示する")}");
            sb.AppendLine($"- 到達目標: {ValueOrDefault(evidence.LearningGoal, "各接続の理由を自分の言葉で説明できる")}");
            sb.AppendLine();

            sb.AppendLine("### 補助情報");
            sb.AppendLine($"- ヒント利用: {evidence.ProgressAfterHint}");
            sb.AppendLine($"- 最終接続状態: {evidence.FinalStateSummary}");
            AppendPlantUml(sb, "正解の接続構成", answerUML);
            AppendPlantUml(sb, "最終状態", currentUML);
            sb.AppendLine();

            sb.AppendLine("## 生成指示");
            sb.AppendLine("上記の確定事実だけを用い、指定された3項目のフィードバックを作成してください。");
            sb.AppendLine("情報が不足する項目では推測せず、確認できた達成状況と基礎知識に基づいて表現してください。");

            return sb.ToString();
        }

        private static string ValueOrDefault(string value, string fallback)
        {
            return string.IsNullOrWhiteSpace(value) ? fallback : value;
        }

        private static void AppendPlantUml(StringBuilder sb, string label, string plantUml)
        {
            if (string.IsNullOrWhiteSpace(plantUml))
            {
                return;
            }

            sb.AppendLine($"- {label} (PlantUML):");
            sb.AppendLine("```plantuml");
            sb.AppendLine(plantUml);
            sb.AppendLine("```");
        }

        #endregion

        #region UI Methods

        private void DisplayFeedback(string feedback)
        {
            DisplayText(_feedbackDisplayText, feedback, "Feedback");

            if (ExercisePanelController.Instance != null)
            {
                ExercisePanelController.Instance.SetFeedbackText(feedback);
            }

            var feedbackTexts = Resources.FindObjectsOfTypeAll<TextMeshProUGUI>();
            foreach (var text in feedbackTexts)
            {
                if (text != null &&
                    text.gameObject.scene.IsValid() &&
                    text.gameObject.name == "FeedbackText")
                {
                    text.text = feedback;
                }
            }
        }

        private void SetFeedbackLoadingState(bool isLoading)
        {
            SetLoadingState(_loadingIndicator, isLoading);
        }

        #endregion
    }
}
