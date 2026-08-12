using System;
using System.Collections.Generic;

namespace TryAR.ProblemGeneration
{
    /// <summary>
    /// AI 問題生成への入力条件（future_plan §6 の「生成条件」に対応）。
    /// ProblemGenerationPolicy が KnowledgeState と概念マップから組み立て、
    /// AIProblemGenerator（D4）がプロンプトに変換する。
    /// </summary>
    [Serializable]
    public class GenerationRequest
    {
        /// <summary>対象学習者ID（participantId と同一体系）</summary>
        public string learnerId;

        /// <summary>依拠する概念マップID</summary>
        public string mapId;

        /// <summary>重点的に問う概念ID（1〜3個）</summary>
        public List<string> targetConceptIds = new List<string>();

        /// <summary>前提として維持する（新たに問わない）概念ID</summary>
        public List<string> maintainConceptIds = new List<string>();

        /// <summary>難易度 1〜5（ScenarioData.Difficulty と同じ尺度）</summary>
        public int difficulty = 1;

        /// <summary>正解接続の本数（MR 実機のケーブルは最大6本）</summary>
        public int connectionCount = 3;
    }
}
