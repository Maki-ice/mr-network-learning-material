using System;
using System.Collections.Generic;

namespace TryAR.ExerciseManage
{
    public sealed class AIFeedbackEvidence
    {
        public string ConfirmedAchievement { get; internal set; }
        public string ReflectionTarget { get; internal set; }
        public string ObservedFact { get; internal set; }
        public string CorrectKnowledge { get; internal set; }
        public string LearningTheme { get; internal set; }
        public string StudyMethod { get; internal set; }
        public string LearningGoal { get; internal set; }
        public string ProgressAfterHint { get; internal set; }
        public string FinalStateSummary { get; internal set; }
        public string ErrorType { get; internal set; }
        public int FailureCount { get; internal set; }
        public bool MayBeOperationDifficulty { get; internal set; }
    }

    public static class AIFeedbackEvidenceBuilder
    {
        private sealed class ErrorGroup
        {
            public string ErrorType;
            public string DevicePair;
            public int Count;
            public ExerciseLogger.ConnectionEvent LatestEvent;
        }

        public static AIFeedbackEvidence Build(ExerciseLogger.ExerciseSession session)
        {
            var evidence = new AIFeedbackEvidence();
            if (session == null)
            {
                return evidence;
            }

            PopulateSessionFacts(evidence, session);

            List<ErrorGroup> groups = CollectErrorGroups(session.connectionEvents);
            if (groups.Count == 0)
            {
                return evidence;
            }

            groups.Sort(CompareGroups);
            ErrorGroup selected = groups[0];
            evidence.ErrorType = selected.ErrorType;
            evidence.FailureCount = selected.Count;
            evidence.ReflectionTarget = selected.DevicePair;
            evidence.ObservedFact = DescribeEvent(selected.LatestEvent, selected.Count);
            PopulateLearningGuidance(evidence, selected.ErrorType);
            return evidence;
        }

        private static void PopulateSessionFacts(
            AIFeedbackEvidence evidence,
            ExerciseLogger.ExerciseSession session)
        {
            ExerciseLogger.ConnectionEvent latestCorrect = FindLatestCorrectEvent(session.connectionEvents);
            if (latestCorrect != null)
            {
                evidence.ConfirmedAchievement =
                    $"{latestCorrect.deviceA} と {latestCorrect.deviceB} を " +
                    $"{latestCorrect.cableType} で正しく接続できました";
            }
            else if (session.isCompleted)
            {
                evidence.ConfirmedAchievement = "必要な接続をすべて完成できました";
            }
            else
            {
                evidence.ConfirmedAchievement =
                    $"必要な接続のうち {session.correctConnectionCount}/{session.totalRequiredConnections} 件を正しく接続できました";
            }

            evidence.ProgressAfterHint = session.hintRequestCount > 0
                ? $"ヒントを{session.hintRequestCount}回利用しました"
                : "ヒントを利用せずに取り組みました";
            evidence.FinalStateSummary =
                $"正しい接続 {session.correctConnectionCount}/{session.totalRequiredConnections}、" +
                $"完了状態 {(session.isCompleted ? "完了" : "未完了")}";
            evidence.MayBeOperationDifficulty = HasRepeatedPartialAttempts(session.connectionEvents);
        }

        private static bool HasRepeatedPartialAttempts(
            List<ExerciseLogger.ConnectionEvent> events)
        {
            if (events == null)
            {
                return false;
            }

            var counts = new Dictionary<string, int>();
            foreach (ExerciseLogger.ConnectionEvent connectionEvent in events)
            {
                if (connectionEvent == null ||
                    !string.Equals(
                        connectionEvent.eventType,
                        "PARTIAL_CONNECT",
                        StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string key = (connectionEvent.deviceA ?? "") + "|" +
                             (connectionEvent.portA ?? "") + "|" +
                             (connectionEvent.cableType ?? "");
                counts.TryGetValue(key, out int count);
                count++;
                if (count >= 2)
                {
                    return true;
                }

                counts[key] = count;
            }

            return false;
        }

        private static ExerciseLogger.ConnectionEvent FindLatestCorrectEvent(
            List<ExerciseLogger.ConnectionEvent> events)
        {
            if (events == null)
            {
                return null;
            }

            for (int i = events.Count - 1; i >= 0; i--)
            {
                ExerciseLogger.ConnectionEvent connectionEvent = events[i];
                if (connectionEvent != null &&
                    string.Equals(connectionEvent.eventType, "CONNECT", StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(connectionEvent.connectionResult, "correct", StringComparison.OrdinalIgnoreCase))
                {
                    return connectionEvent;
                }
            }

            return null;
        }

        private static void PopulateLearningGuidance(
            AIFeedbackEvidence evidence,
            string errorType)
        {
            switch (errorType)
            {
                case ConnectionErrorTypes.WrongCableType:
                    evidence.CorrectKnowledge =
                        "SCとONUの間は光信号を運ぶため光ファイバーを使い、ONUより後は変換されたデジタル信号をLANケーブルで運びます";
                    evidence.LearningTheme = "光信号とデジタル信号に対応するケーブルの違い";
                    evidence.StudyMethod = "機器間の区間、信号の種類、使用するケーブルを対応表にまとめる";
                    evidence.LearningGoal = "各区間でそのケーブルを使う理由を説明できる";
                    break;

                case ConnectionErrorTypes.WrongRouterPort:
                    evidence.CorrectKnowledge =
                        "ルーターのWANポートはONU側の上流ネットワークを受け、LANポートはPCなどの端末側へ接続を提供します";
                    evidence.LearningTheme = "ルーターのWAN側とLAN側の役割の違い";
                    evidence.StudyMethod = "上流ネットワークから端末までの入口と出口を模式図にする";
                    evidence.LearningGoal = "WANポートとLANポートの役割を説明できる";
                    break;

                default:
                    evidence.CorrectKnowledge =
                        "信号はSC、ONU、Wi-Fiルーター、PCの順に流れ、各機器が異なる役割を担当します";
                    evidence.LearningTheme = "SC、ONU、Wi-Fiルーター、PCの機器の役割と信号の流れ";
                    evidence.StudyMethod = "機器を信号の流れ順に並べ、各機器の役割を書き添える";
                    evidence.LearningGoal = "各機器の前後関係を理由付きで説明できる";
                    break;
            }
        }

        private static List<ErrorGroup> CollectErrorGroups(
            List<ExerciseLogger.ConnectionEvent> events)
        {
            var groups = new Dictionary<string, ErrorGroup>();
            if (events == null)
            {
                return new List<ErrorGroup>();
            }

            foreach (ExerciseLogger.ConnectionEvent connectionEvent in events)
            {
                if (connectionEvent == null ||
                    !string.Equals(connectionEvent.eventType, "CONNECT", StringComparison.OrdinalIgnoreCase) ||
                    !string.Equals(connectionEvent.connectionResult, "incorrect", StringComparison.OrdinalIgnoreCase) ||
                    string.IsNullOrWhiteSpace(connectionEvent.errorType))
                {
                    continue;
                }

                string pair = NormalizePair(connectionEvent.deviceA, connectionEvent.deviceB);
                string key = connectionEvent.errorType + "|" + pair;
                if (!groups.TryGetValue(key, out ErrorGroup group))
                {
                    group = new ErrorGroup
                    {
                        ErrorType = connectionEvent.errorType,
                        DevicePair = pair
                    };
                    groups.Add(key, group);
                }

                group.Count++;
                group.LatestEvent = connectionEvent;
            }

            return new List<ErrorGroup>(groups.Values);
        }

        private static int CompareGroups(ErrorGroup left, ErrorGroup right)
        {
            int priority = GetPriority(left.ErrorType).CompareTo(GetPriority(right.ErrorType));
            if (priority != 0)
            {
                return priority;
            }

            return right.Count.CompareTo(left.Count);
        }

        private static int GetPriority(string errorType)
        {
            switch (errorType)
            {
                case ConnectionErrorTypes.WrongCableType:
                    return 0;
                case ConnectionErrorTypes.WrongRouterPort:
                    return 1;
                case ConnectionErrorTypes.WrongDevicePair:
                    return 2;
                case ConnectionErrorTypes.MissingConnection:
                    return 3;
                case ConnectionErrorTypes.ExtraConnection:
                    return 4;
                case ConnectionErrorTypes.PartialConnection:
                    return 5;
                default:
                    return 6;
            }
        }

        private static string NormalizePair(string deviceA, string deviceB)
        {
            string left = string.IsNullOrWhiteSpace(deviceA) ? "不明な機器" : deviceA.Trim();
            string right = string.IsNullOrWhiteSpace(deviceB) ? "不明な機器" : deviceB.Trim();
            return string.Compare(left, right, StringComparison.Ordinal) <= 0
                ? left + " ↔ " + right
                : right + " ↔ " + left;
        }

        private static string DescribeEvent(ExerciseLogger.ConnectionEvent connectionEvent, int count)
        {
            if (connectionEvent == null)
            {
                return "";
            }

            return $"{connectionEvent.deviceA}:{connectionEvent.portA} と " +
                   $"{connectionEvent.deviceB}:{connectionEvent.portB} を " +
                   $"{connectionEvent.cableType} で接続し、不正解と判定された操作が{count}回確認されました";
        }
    }
}
