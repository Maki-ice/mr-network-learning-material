using System;
using System.Collections.Generic;

namespace TryAR.Learning
{
    /// <summary>
    /// ExerciseLogger が保存するセッション JSON の読み取り専用モデル（学習者モデルが使う項目のみ）。
    /// 契約は「JSON ファイル形式」であり ExerciseLogger の C# 型ではない（ADR-1/ADR-7）。
    /// フィールド名は ExerciseLogger.ExerciseSession の JSON 出力と一致必須
    /// （一致は EditMode テスト LearningVocabularyBridgeTests がリフレクションで検証する）。
    /// </summary>
    [Serializable]
    public class SessionLogData
    {
        public string sessionId;
        public string participantId;
        public string completionStatus;
        public int hintRequestCount;
        public float totalDurationSeconds;
        public List<SessionEventRecord> eventRecords = new List<SessionEventRecord>();
    }

    /// <summary>セッション JSON の eventRecords 要素（ExerciseLogger.ExerciseEvent の読み取りサブセット）。</summary>
    [Serializable]
    public class SessionEventRecord
    {
        public string eventType;
        public string connectionResult;
        public string errorType;
        public string relatedConceptId;
    }
}
