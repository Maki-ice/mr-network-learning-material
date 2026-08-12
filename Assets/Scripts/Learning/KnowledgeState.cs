using System;
using System.Collections.Generic;

namespace TryAR.Learning
{
    /// <summary>
    /// 学習者1人の概念別理解度（docs/specifications/KNOWLEDGE_STATE_SCHEMA.md v1.0）のメモリ表現。
    /// JSON との対応のため public フィールド名はスキーマの camelCase に一致させている。
    /// </summary>
    [Serializable]
    public class KnowledgeState
    {
        public string schemaVersion = "1.0";
        public string learnerId;
        public string mapId;
        public string createdAt;
        public string updatedAt;
        public List<string> processedSessionIds = new List<string>();
        public Dictionary<string, ConceptMastery> conceptMastery = new Dictionary<string, ConceptMastery>();

        /// <summary>指定概念のエントリを返す。無ければ初期値 0.5 で作成する。</summary>
        public ConceptMastery GetOrCreate(string conceptId, string timestamp)
        {
            if (!conceptMastery.TryGetValue(conceptId, out ConceptMastery entry))
            {
                entry = new ConceptMastery
                {
                    mastery = MasteryUpdateRules.INITIAL_MASTERY,
                    evidenceCount = 0,
                    lastUpdatedAt = timestamp
                };
                conceptMastery[conceptId] = entry;
            }

            return entry;
        }

        /// <summary>理解度を増減する。0.0〜1.0 にクランプし、evidenceCount を +1 する。</summary>
        public void ApplyDelta(string conceptId, float delta, string timestamp)
        {
            ConceptMastery entry = GetOrCreate(conceptId, timestamp);
            entry.mastery = Clamp01(entry.mastery + delta);
            entry.evidenceCount++;
            entry.lastUpdatedAt = timestamp;
            updatedAt = timestamp;
        }

        /// <summary>指定概念の現在の理解度。未観測なら初期値 0.5 を返す（エントリは作らない）。</summary>
        public float GetMastery(string conceptId)
        {
            return conceptMastery.TryGetValue(conceptId, out ConceptMastery entry)
                ? entry.mastery
                : MasteryUpdateRules.INITIAL_MASTERY;
        }

        /// <summary>指定概念の観測イベント数。未観測なら 0。</summary>
        public int GetEvidenceCount(string conceptId)
        {
            return conceptMastery.TryGetValue(conceptId, out ConceptMastery entry)
                ? entry.evidenceCount
                : 0;
        }

        /// <summary>このセッションを反映済みか（冪等性の判定）。</summary>
        public bool HasProcessed(string sessionId)
        {
            return processedSessionIds.Contains(sessionId);
        }

        /// <summary>セッションを反映済みとして記録する。</summary>
        public void MarkProcessed(string sessionId)
        {
            if (!processedSessionIds.Contains(sessionId))
            {
                processedSessionIds.Add(sessionId);
            }
        }

        internal static float Clamp01(float value)
        {
            if (value < 0f)
            {
                return 0f;
            }

            return value > 1f ? 1f : value;
        }
    }

    /// <summary>概念ごとの理解度エントリ（KNOWLEDGE_STATE_SCHEMA §3）。</summary>
    [Serializable]
    public class ConceptMastery
    {
        public float mastery = MasteryUpdateRules.INITIAL_MASTERY;
        public int evidenceCount;
        public string lastUpdatedAt;
    }
}
