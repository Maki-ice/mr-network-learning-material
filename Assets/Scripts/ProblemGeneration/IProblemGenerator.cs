using System;
using System.Collections.Generic;
using TryAR.Learning;

namespace TryAR.ProblemGeneration
{
    /// <summary>
    /// AI 問題生成の呼び出し口。実装は D4 の AIProblemGenerator
    /// （BaseLLMManager 継承のため Assembly-CSharp 側に置く。ADR-7 参照）。
    /// テストでは本インターフェースのフェイクを使う。
    /// </summary>
    public interface IProblemGenerator
    {
        /// <summary>
        /// 生成条件に基づき問題を生成する。非同期（コルーチン/コールバック）前提。
        /// </summary>
        /// <param name="request">ProblemGenerationPolicy が組み立てた生成条件</param>
        /// <param name="onSuccess">検証済みの生成問題を受け取るコールバック</param>
        /// <param name="onError">再生成・フォールバックを含め生成できなかった場合の理由</param>
        void RequestProblem(GenerationRequest request, Action<GeneratedProblemData> onSuccess, Action<string> onError);
    }

    /// <summary>生成問題の検証結果。</summary>
    public class ProblemValidationResult
    {
        public bool IsValid => Errors.Count == 0;
        public List<string> Errors = new List<string>();
    }

    /// <summary>
    /// 生成問題の検証（GENERATED_PROBLEM_SCHEMA §5 の4段階）。実装は D5。
    /// 不合格の問題は修復せず棄却する（ADR-4）。
    /// </summary>
    public interface IGeneratedProblemValidator
    {
        /// <summary>生成問題を検証する。概念マップは targetConcepts の語彙検査に使う。</summary>
        ProblemValidationResult Validate(GeneratedProblemData problem, ConceptMapData conceptMap);
    }
}
