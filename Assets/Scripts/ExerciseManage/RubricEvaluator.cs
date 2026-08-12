using UnityEngine;
using System.Collections.Generic;

namespace TryAR.ExerciseManage
{
    /// <summary>
    /// 学習者のパフォーマンスを評価し、グレードと苦労パターンを提供
    /// ExerciseLogger.Instance.CurrentSession から直接データを読み取る
    /// </summary>
    public class RubricEvaluator : MonoBehaviour
    {
        #region Singleton
        public static RubricEvaluator Instance { get; private set; }
        #endregion

        #region Enums and Structs
        /// <summary>
        /// パフォーマンスグレード
        /// </summary>
        public enum PerformanceGrade
        {
            A,  // 優秀: 0 errors, < 5 min, 0 hints
            B,  // 良好: ≤ 2 errors, < 7 min, ≤ 2 hints
            C,  // 普通: ≤ 5 errors, < 10 min, ≤ 5 hints
            D   // 要改善: > 5 errors or ≥ 10 min or > 5 hints
        }

        /// <summary>
        /// 苦労パターン情報
        /// </summary>
        [System.Serializable]
        public struct StrugglePattern
        {
            public string DevicePair;
            public int FailureCount;
            public string Description;

            public StrugglePattern(string devicePair, int failureCount, string description)
            {
                DevicePair = devicePair;
                FailureCount = failureCount;
                Description = description;
            }
        }

        /// <summary>
        /// スキャフォールディングレベル（ヒントの詳細度）
        /// </summary>
        public enum ScaffoldingLevel
        {
            Minimal,    // エラー少 → 曖昧なヒント
            Moderate,   // 中間 → バランスの取れたヒント
            Direct      // エラー多 → 直接的な指示
        }
        #endregion

        #region Grade Thresholds
        [Header("Grade A Thresholds")]
        [SerializeField] private int _gradeAMaxErrors = 0;
        [SerializeField] private float _gradeAMaxTimeMinutes = 5f;
        [SerializeField] private int _gradeAMaxHints = 0;

        [Header("Grade B Thresholds")]
        [SerializeField] private int _gradeBMaxErrors = 2;
        [SerializeField] private float _gradeBMaxTimeMinutes = 7f;
        [SerializeField] private int _gradeBMaxHints = 2;

        [Header("Grade C Thresholds")]
        [SerializeField] private int _gradeCMaxErrors = 5;
        [SerializeField] private float _gradeCMaxTimeMinutes = 10f;
        [SerializeField] private int _gradeCMaxHints = 5;

        [Header("Scaffolding Thresholds")]
        [SerializeField] private int _minimalScaffoldingMaxErrors = 2;
        [SerializeField] private int _directScaffoldingMinErrors = 5;
        #endregion

        #region Cached State
        private PerformanceGrade _currentGrade = PerformanceGrade.D;
        private List<StrugglePattern> _strugglesCache = new List<StrugglePattern>();
        private ScaffoldingLevel _currentScaffoldingLevel = ScaffoldingLevel.Moderate;
        #endregion

        #region Public Properties
        /// <summary>
        /// 現在のパフォーマンスグレード
        /// </summary>
        public PerformanceGrade CurrentGrade => _currentGrade;

        /// <summary>
        /// 現在のスキャフォールディングレベル
        /// </summary>
        public ScaffoldingLevel CurrentScaffoldingLevel => _currentScaffoldingLevel;

        /// <summary>
        /// 検出された苦労パターン
        /// </summary>
        public List<StrugglePattern> CurrentStruggles => _strugglesCache;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }
        #endregion

        #region Public Methods
        /// <summary>
        /// 現在のセッションデータを評価し、グレードと苦労パターンを更新
        /// </summary>
        public void Evaluate()
        {
            if (ExerciseLogger.Instance == null || ExerciseLogger.Instance.CurrentSession == null)
            {
                Debug.LogWarning("[RubricEvaluator] セッションデータがありません。");
                return;
            }

            var session = ExerciseLogger.Instance.CurrentSession;

            // グレード計算
            _currentGrade = CalculateGrade(session);
            Debug.Log($"[RubricEvaluator] Grade: {_currentGrade}");

            // スキャフォールディングレベル計算
            _currentScaffoldingLevel = CalculateScaffoldingLevel(session.errorCount);
            Debug.Log($"[RubricEvaluator] Scaffolding Level: {_currentScaffoldingLevel}");

            // 苦労パターン分析
            _strugglesCache = AnalyzeStruggles(session);
            if (_strugglesCache.Count > 0)
            {
                Debug.Log($"[RubricEvaluator] Struggles: {string.Join(", ", _strugglesCache.ConvertAll(s => s.DevicePair))}");
            }
        }

        /// <summary>
        /// 現在のエラー数に基づいてスキャフォールディングレベルを取得
        /// リアルタイムでの評価用（セッション途中でも使用可能）
        /// </summary>
        public ScaffoldingLevel GetCurrentScaffoldingLevel()
        {
            if (ExerciseLogger.Instance == null || ExerciseLogger.Instance.CurrentSession == null)
            {
                return ScaffoldingLevel.Moderate;
            }

            int errorCount = ExerciseLogger.Instance.CurrentSession.errorCount;
            return CalculateScaffoldingLevel(errorCount);
        }

        /// <summary>
        /// スキャフォールディングレベルに基づくプロンプト指示文を取得
        /// </summary>
        public string GetScaffoldingInstruction()
        {
            var level = GetCurrentScaffoldingLevel();

            switch (level)
            {
                case ScaffoldingLevel.Minimal:
                    return @"
## スキャフォールディング指示（低サポートモード）
学習者はエラーが少なく、自力で解決できる可能性が高いです。
- 提供するヒントは曖昧で間接的な示唆にしてください
- 答えを直接言わないでください
- 「〜を考えてみましょう」「〜を確認してみてください」のような表現を使ってください";

                case ScaffoldingLevel.Direct:
                    return @"
## スキャフォールディング指示（高サポートモード）
学習者が苦労しています。具体的なサポートが必要です。
- 具体的で直接的な指示を提供してください
- 次に何をすべきか明確に伝えてください
- デバイス名とポート名を具体的に指示してください
- 例：「SCの光ファイバーポートとONUのFiberポートを光ファイバーケーブルで接続してください」";

                default:
                    return @"
## スキャフォールディング指示（標準モード）
バランスの取れたヒントを提供してください。
- ある程度の方向性を示しつつ、考える余地を残してください
- 必要に応じて具体的なアドバイスも含めてください";
            }
        }

        /// <summary>
        /// 苦労パターンを自然言語の要約として取得
        /// </summary>
        public string GetStruggleSummary()
        {
            if (_strugglesCache.Count == 0)
            {
                return "特に目立った苦労は見られませんでした。";
            }

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("検出された苦労パターン：");
            
            foreach (var struggle in _strugglesCache)
            {
                sb.AppendLine($"- {struggle.Description}");
            }

            return sb.ToString();
        }

        /// <summary>
        /// グレードを日本語で取得
        /// </summary>
        public string GetGradeDescription()
        {
            switch (_currentGrade)
            {
                case PerformanceGrade.A:
                    return "A（優秀）: 素晴らしい成績です！";
                case PerformanceGrade.B:
                    return "B（良好）: 良い成績です。";
                case PerformanceGrade.C:
                    return "C（普通）: もう少し練習すればさらに上達できます。";
                case PerformanceGrade.D:
                    return "D（要改善）: 基礎から復習することをお勧めします。";
                default:
                    return "評価不明";
            }
        }
        #endregion

        #region Private Methods
        private PerformanceGrade CalculateGrade(ExerciseLogger.ExerciseSession session)
        {
            int errors = session.errorCount;
            float timeMinutes = session.totalDurationSeconds / 60f;
            int hints = session.hintRequestCount;

            // Grade A: 最も厳しい条件
            if (errors <= _gradeAMaxErrors && 
                timeMinutes < _gradeAMaxTimeMinutes && 
                hints <= _gradeAMaxHints)
            {
                return PerformanceGrade.A;
            }

            // Grade B
            if (errors <= _gradeBMaxErrors && 
                timeMinutes < _gradeBMaxTimeMinutes && 
                hints <= _gradeBMaxHints)
            {
                return PerformanceGrade.B;
            }

            // Grade C
            if (errors <= _gradeCMaxErrors && 
                timeMinutes < _gradeCMaxTimeMinutes && 
                hints <= _gradeCMaxHints)
            {
                return PerformanceGrade.C;
            }

            // Grade D: それ以外
            return PerformanceGrade.D;
        }

        private ScaffoldingLevel CalculateScaffoldingLevel(int errorCount)
        {
            if (errorCount <= _minimalScaffoldingMaxErrors)
            {
                return ScaffoldingLevel.Minimal;
            }
            else if (errorCount >= _directScaffoldingMinErrors)
            {
                return ScaffoldingLevel.Direct;
            }
            else
            {
                return ScaffoldingLevel.Moderate;
            }
        }

        private List<StrugglePattern> AnalyzeStruggles(ExerciseLogger.ExerciseSession session)
        {
            var struggles = new List<StrugglePattern>();
            var devicePairAttempts = new Dictionary<string, int>();

            // 接続イベントを分析
            if (session.connectionEvents == null || session.connectionEvents.Count == 0)
            {
                return struggles;
            }

            foreach (var evt in session.connectionEvents)
            {
                // デバイスペアのキーを作成（アルファベット順でソートして正規化）
                string deviceA = evt.deviceA ?? "Unknown";
                string deviceB = evt.deviceB ?? "Unknown";
                string pairKey = string.Compare(deviceA, deviceB) < 0 
                    ? $"{deviceA}-{deviceB}" 
                    : $"{deviceB}-{deviceA}";

                if (!devicePairAttempts.ContainsKey(pairKey))
                {
                    devicePairAttempts[pairKey] = 0;
                }

                if (evt.eventType == "CONNECT")
                {
                    devicePairAttempts[pairKey]++;
                }
            }

            // 複数回試行されたペアを苦労パターンとして検出
            foreach (var kvp in devicePairAttempts)
            {
                if (kvp.Value >= 2)  // 2回以上試行 = 苦労の兆候
                {
                    string[] devices = kvp.Key.Split('-');
                    string description = $"{devices[0]}と{devices[1]}の接続に{kvp.Value}回試行しました";
                    
                    struggles.Add(new StrugglePattern(
                        kvp.Key,
                        kvp.Value,
                        description
                    ));
                }
            }

            // 失敗回数が多い順にソート
            struggles.Sort((a, b) => b.FailureCount.CompareTo(a.FailureCount));

            return struggles;
        }
        #endregion
    }
}
