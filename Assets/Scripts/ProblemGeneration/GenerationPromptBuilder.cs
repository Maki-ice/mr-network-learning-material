using System.Collections.Generic;
using System.Text;

namespace TryAR.ProblemGeneration
{
    /// <summary>
    /// 生成条件（GenerationRequest）から LLM へのユーザープロンプトを組み立てる。
    /// 形式は D3 のシステムプロンプト（problem_generation_system_prompt.txt）の
    /// 「入力の読み方」節・生成例の入力形式と一致させること（変更時は両方を更新する）。
    /// </summary>
    public static class GenerationPromptBuilder
    {
        /// <summary>初回のユーザープロンプトを組み立てる。</summary>
        public static string BuildUserPrompt(GenerationRequest request)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"対象学習者: {request.learnerId}");
            sb.AppendLine($"重点概念: {JoinOrNone(request.targetConceptIds)}");
            sb.AppendLine($"維持する概念: {JoinOrNone(request.maintainConceptIds)}");
            sb.AppendLine($"難易度: {request.difficulty}");
            sb.AppendLine($"接続本数: {request.connectionCount}");
            return sb.ToString();
        }

        /// <summary>
        /// 検証不合格後の再生成プロンプトを組み立てる（不合格理由を明示して自己修正を促す。ADR-4）。
        /// </summary>
        public static string BuildRetryUserPrompt(GenerationRequest request, IReadOnlyList<string> validationErrors)
        {
            var sb = new StringBuilder();
            sb.AppendLine(BuildUserPrompt(request));
            sb.AppendLine("前回の出力は次の検証に不合格でした。すべて修正し、JSON オブジェクト1個だけを出力し直してください。");
            foreach (string error in validationErrors)
            {
                sb.AppendLine($"- {error}");
            }

            return sb.ToString();
        }

        private static string JoinOrNone(List<string> values)
        {
            return values == null || values.Count == 0 ? "（指定なし）" : string.Join(", ", values);
        }
    }
}
