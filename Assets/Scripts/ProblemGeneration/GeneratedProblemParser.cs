using System;
using Newtonsoft.Json;

namespace TryAR.ProblemGeneration
{
    /// <summary>GeneratedProblemParser.TryParse の結果。</summary>
    public class ProblemParseResult
    {
        public bool Success;
        public GeneratedProblemData Problem;
        public string Error;
    }

    /// <summary>
    /// LLM 応答テキストを GeneratedProblemData にパースする。
    /// システムプロンプトは「JSON のみ」を指示しているが、LLM がコードフェンスや
    /// 前置きを付けるケースに備えて JSON オブジェクト部分の抽出を行う（内容の修復はしない。ADR-4）。
    /// </summary>
    public static class GeneratedProblemParser
    {
        public static ProblemParseResult TryParse(string responseText)
        {
            var result = new ProblemParseResult();

            if (string.IsNullOrWhiteSpace(responseText))
            {
                result.Error = "応答が空です。";
                return result;
            }

            string json = ExtractJsonObject(responseText);
            if (json == null)
            {
                result.Error = "応答に JSON オブジェクトが見つかりません。";
                return result;
            }

            try
            {
                result.Problem = JsonConvert.DeserializeObject<GeneratedProblemData>(json);
            }
            catch (Exception ex)
            {
                result.Error = $"JSON のパースに失敗しました: {ex.Message}";
                return result;
            }

            if (result.Problem == null)
            {
                result.Error = "JSON のパース結果が null です。";
                return result;
            }

            result.Success = true;
            return result;
        }

        /// <summary>最初の '{' から最後の '}' までを JSON 候補として抜き出す（フェンス・前置き対策）。</summary>
        private static string ExtractJsonObject(string text)
        {
            int start = text.IndexOf('{');
            int end = text.LastIndexOf('}');
            if (start < 0 || end <= start)
            {
                return null;
            }

            return text.Substring(start, end - start + 1);
        }
    }
}
