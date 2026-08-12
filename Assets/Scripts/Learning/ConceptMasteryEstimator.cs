using System.Collections.Generic;

namespace TryAR.Learning
{
    /// <summary>
    /// セッションログから概念理解度を更新する（理解度更新ルール v0。
    /// ADAPTIVE_GENERATION_ARCHITECTURE.md §5 の表が仕様の正）。
    /// 係数は MasteryUpdateRules に集約。処理済みセッションはスキップする（冪等）。
    /// </summary>
    public class ConceptMasteryEstimator
    {
        private const string EventTypeCheck = "CHECK";
        private const string StatusCompleted = "completed";
        private const string StatusInterrupted = "interrupted";
        private const string StatusFailed = "failed";
        private const string TopologyConceptId = "topology.basic_home_network";

        /// <summary>
        /// セッション完了時に加点する概念（§5.1 の正解接続→関連概念マップの合算。
        /// ConnectionErrorConceptMap（減点側）と対になる加点側マスタ）。
        /// </summary>
        public static readonly string[] CompletionAwardConceptIds =
        {
            "connection.sc_onu",
            "cable.optical_role",
            "connection.onu_router",
            "device.onu_role",
            "port.router_wan",
            "cable.lan_role",
            "connection.router_pc",
            "port.router_lan",
            "topology.basic_home_network",
            "device.router_role"
        };

        /// <summary>
        /// セッション1件を KnowledgeState に反映する。
        /// </summary>
        /// <param name="session">セッションログ（LearnerHistoryStore が読んだもの）</param>
        /// <param name="state">更新対象の学習者モデル</param>
        /// <param name="now">現在時刻 yyyy-MM-dd HH:mm:ss</param>
        /// <returns>反映した場合 true。処理済み・sessionId 無しはスキップして false</returns>
        public bool Apply(SessionLogData session, KnowledgeState state, string now)
        {
            if (session == null || state == null || string.IsNullOrEmpty(session.sessionId))
            {
                return false;
            }

            if (state.HasProcessed(session.sessionId))
            {
                return false;
            }

            ApplyErrorRules(session, state, now);
            ApplyCompletionRules(session, state, now);

            state.MarkProcessed(session.sessionId);
            state.updatedAt = now;
            return true;
        }

        /// <summary>ルール1・2: CHECK の誤接続イベントで減点。同一誤りの繰り返しは減点を強める。</summary>
        private static void ApplyErrorRules(SessionLogData session, KnowledgeState state, string now)
        {
            var seenErrorKeys = new HashSet<string>();

            foreach (SessionEventRecord record in session.eventRecords)
            {
                if (record.eventType != EventTypeCheck ||
                    string.IsNullOrEmpty(record.errorType) ||
                    string.IsNullOrEmpty(record.relatedConceptId))
                {
                    continue;
                }

                string key = record.errorType + "|" + record.relatedConceptId;
                float delta = seenErrorKeys.Add(key)
                    ? MasteryUpdateRules.WRONG_ATTEMPT_DELTA
                    : MasteryUpdateRules.REPEATED_ERROR_DELTA;

                state.ApplyDelta(record.relatedConceptId, delta, now);
            }
        }

        /// <summary>ルール3〜5: セッションの完了状態に応じた加点・減点。</summary>
        private static void ApplyCompletionRules(SessionLogData session, KnowledgeState state, string now)
        {
            if (session.completionStatus == StatusCompleted)
            {
                bool isFast =
                    session.hintRequestCount <= MasteryUpdateRules.FAST_COMPLETION_MAX_HINTS &&
                    session.totalDurationSeconds <= MasteryUpdateRules.FAST_COMPLETION_SECONDS;

                float delta = isFast
                    ? MasteryUpdateRules.FAST_CORRECT_DELTA
                    : MasteryUpdateRules.HINTED_CORRECT_DELTA;

                foreach (string conceptId in CompletionAwardConceptIds)
                {
                    state.ApplyDelta(conceptId, delta, now);
                }

                return;
            }

            if (session.completionStatus == StatusInterrupted || session.completionStatus == StatusFailed)
            {
                state.ApplyDelta(TopologyConceptId, MasteryUpdateRules.INCOMPLETE_DELTA, now);
            }
        }
    }
}
