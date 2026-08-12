using System;
using System.Collections;
using TryAR.ExerciseManage;
using TryAR.Learning;
using UnityEngine;

namespace TryAR.ProblemGeneration
{
    /// <summary>
    /// 公開版では外部APIによる問題生成を無効化する互換コンポーネント。
    /// 呼び出し側は既存の静的シナリオへフォールバックする。
    /// </summary>
    public class AIProblemGenerator : BaseLLMManager, IProblemGenerator
    {
        #region Serialized Fields

        [Header("Problem Generation Settings")]
        [Tooltip("問題生成用システムプロンプトのファイル名（StreamingAssets/AIHintConfig 内）")]
        [SerializeField] private string _promptFileName = "problem_generation_system_prompt.txt";

        [Tooltip("応答の最大トークン数")]
        [SerializeField] private int _maxTokens = 2000;

        [Tooltip("温度パラメータ（構造化出力のため低めを既定とする）")]
        [SerializeField] private float _temperature = 0.4f;

        [Tooltip("検証不合格時の再生成回数の上限")]
        [SerializeField] private int _maxRetryCount = 2;

        #endregion

        #region Private Fields

        private ConceptMapData _conceptMap;

        protected override string Tag => "[AIProblemGenerator]";

        /// <summary>システムプロンプト読込失敗時のフォールバック（最低限の指示のみ）</summary>
        private const string FallbackPrompt =
            "あなたはネットワーク構築演習の問題生成器です。GENERATED_PROBLEM_SCHEMA v1.0 に準拠した JSON オブジェクト1個だけを出力してください。";

        #endregion

        #region Unity Lifecycle

        private void Start()
        {
            LoadSystemPrompt(_promptFileName, FallbackPrompt);
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// 検証に使う概念マップを設定する（LearningAnalyticsManager 等の統合側が注入する）。
        /// 未設定でも動くが、概念IDの存在検査がスキップされる。
        /// </summary>
        public void SetConceptMap(ConceptMapData conceptMap)
        {
            _conceptMap = conceptMap;
        }

        /// <summary>生成条件に基づき問題を生成する（IProblemGenerator 実装）。</summary>
        public void RequestProblem(
            GenerationRequest request,
            Action<GeneratedProblemData> onSuccess,
            Action<string> onError)
        {
            if (request == null)
            {
                onError?.Invoke("生成条件が null です。");
                return;
            }

            onError?.Invoke("公開版では外部APIによる問題生成を使用しません。静的シナリオを使用してください。");
        }

        #endregion

        #region Private Methods

        private IEnumerator GenerateCoroutine(
            GenerationRequest request,
            Action<GeneratedProblemData> onSuccess,
            Action<string> onError)
        {
            _isRequesting = true;
            var session = new GenerationSession(request, _maxRetryCount, new GeneratedProblemValidator(), _conceptMap);

            while (true)
            {
                string response = null;
                string apiError = null;

                yield return SendLLMRequestAsync(
                    session.CurrentUserPrompt,
                    _maxTokens,
                    _temperature,
                    text => response = text,
                    error => apiError = error);

                if (apiError != null)
                {
                    // 通信エラーは再生成で直らないため即終了する
                    _isRequesting = false;
                    onError?.Invoke(apiError);
                    yield break;
                }

                GenerationOutcome outcome = session.HandleResponse(response);
                if (outcome.Success)
                {
                    Debug.Log($"{Tag} 生成成功: {outcome.Problem.problemId}");
                    _isRequesting = false;
                    onSuccess?.Invoke(outcome.Problem);
                    yield break;
                }

                Debug.LogWarning($"{Tag} 検証不合格: {string.Join(" / ", outcome.Errors)}");
                if (!session.CanRetry)
                {
                    _isRequesting = false;
                    onError?.Invoke(
                        $"問題の生成に {_maxRetryCount + 1} 回失敗しました。静的シナリオを使用してください。\n" +
                        string.Join("\n", session.AttemptErrorLog));
                    yield break;
                }
            }
        }

        #endregion
    }
}
