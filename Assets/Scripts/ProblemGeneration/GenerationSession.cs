using System.Collections.Generic;
using TryAR.Learning;

namespace TryAR.ProblemGeneration
{
    /// <summary>GenerationSession.HandleResponse の結果。</summary>
    public class GenerationOutcome
    {
        public bool Success;
        public GeneratedProblemData Problem;
        public List<string> Errors = new List<string>();
    }

    /// <summary>
    /// 問題生成1回分の試行ループ（プロンプト更新・リトライ判断）の純粋ロジック。
    /// API 通信を持たないため EditMode テストで検証できる。
    /// 使い方: CurrentUserPrompt を送信 → 応答を HandleResponse → Success でなければ
    /// CanRetry を見て再送（CurrentUserPrompt は不合格理由付きに更新済み）。
    /// </summary>
    public class GenerationSession
    {
        private readonly GenerationRequest _request;
        private readonly int _maxRetryCount;
        private readonly IGeneratedProblemValidator _validator;
        private readonly ConceptMapData _conceptMap;
        private int _failedAttempts;

        /// <summary>次に送信すべきユーザープロンプト。</summary>
        public string CurrentUserPrompt { get; private set; }

        /// <summary>これまでの全試行の不合格理由（最終エラー報告用）。</summary>
        public List<string> AttemptErrorLog { get; } = new List<string>();

        /// <summary>まだ再試行できるか。</summary>
        public bool CanRetry => _failedAttempts <= _maxRetryCount;

        public GenerationSession(
            GenerationRequest request,
            int maxRetryCount,
            IGeneratedProblemValidator validator,
            ConceptMapData conceptMap = null)
        {
            _request = request;
            _maxRetryCount = maxRetryCount;
            _validator = validator;
            _conceptMap = conceptMap;
            CurrentUserPrompt = GenerationPromptBuilder.BuildUserPrompt(request);
        }

        /// <summary>
        /// LLM 応答を処理する。不合格なら再生成用プロンプトへ更新し、失敗回数を進める。
        /// </summary>
        public GenerationOutcome HandleResponse(string responseText)
        {
            var outcome = new GenerationOutcome();

            ProblemParseResult parsed = GeneratedProblemParser.TryParse(responseText);
            if (!parsed.Success)
            {
                outcome.Errors.Add(parsed.Error);
            }
            else
            {
                ProblemValidationResult validation = _validator.Validate(parsed.Problem, _conceptMap);
                if (validation.IsValid)
                {
                    outcome.Success = true;
                    outcome.Problem = parsed.Problem;
                    return outcome;
                }

                outcome.Errors.AddRange(validation.Errors);
            }

            _failedAttempts++;
            AttemptErrorLog.Add($"試行{_failedAttempts}: {string.Join(" / ", outcome.Errors)}");
            CurrentUserPrompt = GenerationPromptBuilder.BuildRetryUserPrompt(_request, outcome.Errors);
            return outcome;
        }
    }
}
