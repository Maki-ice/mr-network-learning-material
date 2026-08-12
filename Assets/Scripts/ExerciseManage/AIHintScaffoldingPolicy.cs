using System;
using System.Collections.Generic;
using System.Text;

namespace TryAR.ExerciseManage
{
    /// <summary>
    /// Result of selecting how much information an AI hint may disclose.
    /// </summary>
    public sealed class AIHintStageDecision
    {
        public AIHintStageDecision(
            int baseStage,
            int stage,
            string reason,
            string repeatedIncorrectPair,
            string progressDescription,
            bool isCompleted)
        {
            BaseStage = baseStage;
            Stage = stage;
            Reason = reason ?? string.Empty;
            RepeatedIncorrectPair = repeatedIncorrectPair ?? string.Empty;
            ProgressDescription = progressDescription ?? string.Empty;
            IsCompleted = isCompleted;
        }

        public int BaseStage { get; }
        public int Stage { get; }
        public string Reason { get; }
        public string RepeatedIncorrectPair { get; }
        public string ProgressDescription { get; }
        public bool IsCompleted { get; }
    }

    /// <summary>
    /// Selects the three-stage hint level from request count and learner actions.
    /// This class is deliberately independent from Unity lifecycle state.
    /// </summary>
    public static class AIHintScaffoldingPolicy
    {
        private const string CorrectResult = "correct";
        private const string ConnectEvent = "CONNECT";

        public static AIHintStageDecision Decide(
            int requestCount,
            bool isCompleted,
            bool hasPreviousHint,
            bool stateChanged,
            int correctProgress,
            IList<ExerciseLogger.ConnectionEvent> connectionEvents)
        {
            if (isCompleted)
            {
                return new AIHintStageDecision(0, 0, "演習完了", string.Empty, "完了", true);
            }

            int baseStage = GetBaseStage(requestCount);
            string progressDescription = GetProgressDescription(hasPreviousHint, stateChanged, correctProgress);
            string repeatedPair = FindRepeatedIncorrectPair(connectionEvents, out int repeatedCount);

            if (!string.IsNullOrEmpty(repeatedPair))
            {
                return new AIHintStageDecision(
                    baseStage,
                    Math.Min(3, baseStage + 1),
                    $"同じ機器ペアで誤接続を{repeatedCount}回検出",
                    repeatedPair,
                    progressDescription,
                    false);
            }

            if (hasPreviousHint && !stateChanged && correctProgress <= 0)
            {
                return new AIHintStageDecision(
                    baseStage,
                    Math.Min(3, baseStage + 1),
                    "前回のヒントから接続状態に変化がない",
                    string.Empty,
                    progressDescription,
                    false);
            }

            string reason = correctProgress > 0
                ? "進展があるため基本段階を維持"
                : "ヒント要求回数に基づく基本段階";

            return new AIHintStageDecision(
                baseStage,
                baseStage,
                reason,
                string.Empty,
                progressDescription,
                false);
        }

        public static string BuildControlBlock(AIHintStageDecision decision)
        {
            if (decision == null)
            {
                throw new ArgumentNullException(nameof(decision));
            }

            var builder = new StringBuilder();
            builder.AppendLine("## 今回のヒント制御");
            builder.AppendLine($"- 基本段階: {decision.BaseStage}");
            builder.AppendLine($"- 適応後段階: {decision.Stage}");
            builder.AppendLine($"- 段階を進めた理由: {decision.Reason}");
            builder.AppendLine($"- 今回の対象: {GetFocusDescription(decision)}");
            builder.AppendLine($"- 前回からの進展: {decision.ProgressDescription}");
            builder.AppendLine($"- この段階で開示してよい情報: {GetDisclosureRule(decision)}");
            builder.AppendLine("- 上記の段階を最優先し、未解決の接続1件だけを扱うこと");
            return builder.ToString();
        }

        private static int GetBaseStage(int requestCount)
        {
            if (requestCount <= 1)
            {
                return 1;
            }

            return requestCount <= 3 ? 2 : 3;
        }

        private static string GetFocusDescription(AIHintStageDecision decision)
        {
            return string.IsNullOrEmpty(decision.RepeatedIncorrectPair)
                ? "正解との差分から、上流側を優先して未解決の接続を1件選ぶ"
                : decision.RepeatedIncorrectPair;
        }

        private static string GetDisclosureRule(AIHintStageDecision decision)
        {
            if (decision.IsCompleted)
            {
                return "修正不要であることだけ";
            }

            switch (decision.Stage)
            {
                case 1:
                    return "対象機器の役割と考える問いのみ。接続相手、ポート、正解ケーブルは開示しない";
                case 2:
                    return "接続する機器2つと役割。正解ポートと正解ケーブルは原則として開示しない";
                default:
                    return "機器、ポート、ケーブル、理由";
            }
        }

        private static string GetProgressDescription(
            bool hasPreviousHint,
            bool stateChanged,
            int correctProgress)
        {
            if (!hasPreviousHint)
            {
                return "初回";
            }

            if (correctProgress > 0)
            {
                return $"正しい接続が{correctProgress}本増加";
            }

            return stateChanged ? "接続状態に変化あり" : "接続状態に変化なし";
        }

        private static string FindRepeatedIncorrectPair(
            IList<ExerciseLogger.ConnectionEvent> connectionEvents,
            out int repeatedCount)
        {
            repeatedCount = 0;
            if (connectionEvents == null)
            {
                return string.Empty;
            }

            var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var displays = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (ExerciseLogger.ConnectionEvent connectionEvent in connectionEvents)
            {
                if (!IsConnectWithPair(connectionEvent))
                {
                    continue;
                }

                string first = connectionEvent.deviceA.Trim();
                string second = connectionEvent.deviceB.Trim();
                if (StringComparer.OrdinalIgnoreCase.Compare(first, second) > 0)
                {
                    string temporary = first;
                    first = second;
                    second = temporary;
                }

                string key = first + "\u001f" + second;
                displays[key] = first + " ↔ " + second;

                if (string.Equals(connectionEvent.connectionResult, CorrectResult, StringComparison.OrdinalIgnoreCase))
                {
                    counts[key] = 0;
                    continue;
                }

                if (string.IsNullOrWhiteSpace(connectionEvent.connectionResult))
                {
                    continue;
                }

                counts.TryGetValue(key, out int count);
                counts[key] = count + 1;
            }

            string selectedKey = string.Empty;
            foreach (KeyValuePair<string, int> entry in counts)
            {
                if (entry.Value < 2 || entry.Value <= repeatedCount)
                {
                    continue;
                }

                selectedKey = entry.Key;
                repeatedCount = entry.Value;
            }

            return string.IsNullOrEmpty(selectedKey) ? string.Empty : displays[selectedKey];
        }

        private static bool IsConnectWithPair(ExerciseLogger.ConnectionEvent connectionEvent)
        {
            return connectionEvent != null &&
                   string.Equals(connectionEvent.eventType, ConnectEvent, StringComparison.OrdinalIgnoreCase) &&
                   !string.IsNullOrWhiteSpace(connectionEvent.deviceA) &&
                   !string.IsNullOrWhiteSpace(connectionEvent.deviceB);
        }
    }
}
