using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

namespace TryAR.Learning
{
    /// <summary>セッション JSON の供給元1件。sourceName はエラー報告用の識別子（ファイル名等）。</summary>
    public class SessionJsonEntry
    {
        public string SourceName;
        public string Json;
    }

    /// <summary>
    /// セッション JSON の供給元の抽象化。実機はディレクトリ実装、テストはインメモリ実装を使う。
    /// </summary>
    public interface ISessionJsonSource
    {
        IEnumerable<SessionJsonEntry> EnumerateSessionJson();
    }

    /// <summary>ディレクトリ内の *.json をセッション JSON として列挙する実機用実装。</summary>
    public class DirectorySessionJsonSource : ISessionJsonSource
    {
        private readonly string _directory;

        public DirectorySessionJsonSource(string directory)
        {
            _directory = directory;
        }

        public IEnumerable<SessionJsonEntry> EnumerateSessionJson()
        {
            if (!Directory.Exists(_directory))
            {
                yield break;
            }

            foreach (string path in Directory.GetFiles(_directory, "*.json"))
            {
                yield return new SessionJsonEntry
                {
                    SourceName = Path.GetFileName(path),
                    Json = File.ReadAllText(path)
                };
            }
        }
    }

    /// <summary>LearnerHistoryStore.LoadAll の結果。パース不能なファイルは Errors に記録しスキップする。</summary>
    public class SessionLoadResult
    {
        public List<SessionLogData> Sessions = new List<SessionLogData>();
        public List<string> Errors = new List<string>();
    }

    /// <summary>
    /// 保存済みセッション JSON（ExerciseLogger 出力）の読み込み境界（ADR-1: ファイル境界）。
    /// ExerciseLogger 本体には依存しない。
    /// </summary>
    public class LearnerHistoryStore
    {
        private readonly ISessionJsonSource _source;

        public LearnerHistoryStore(ISessionJsonSource source)
        {
            _source = source ?? throw new ArgumentNullException(nameof(source));
        }

        /// <summary>
        /// セッション JSON 1件をパースする（テスト・ツールからも使う共通入口）。
        /// 不正な JSON は例外を投げる。
        /// </summary>
        public static SessionLogData ParseSessionJson(string json)
        {
            SessionLogData session = JsonConvert.DeserializeObject<SessionLogData>(json);
            if (session != null && session.eventRecords == null)
            {
                session.eventRecords = new List<SessionEventRecord>();
            }

            return session;
        }

        /// <summary>全セッションを読み込む。壊れた JSON はスキップして Errors に理由を残す。</summary>
        public SessionLoadResult LoadAll()
        {
            var result = new SessionLoadResult();

            foreach (SessionJsonEntry entry in _source.EnumerateSessionJson())
            {
                try
                {
                    SessionLogData session = ParseSessionJson(entry.Json);
                    if (session == null || string.IsNullOrEmpty(session.sessionId))
                    {
                        result.Errors.Add($"{entry.SourceName}: sessionId が無いためスキップしました。");
                        continue;
                    }

                    result.Sessions.Add(session);
                }
                catch (Exception ex)
                {
                    result.Errors.Add($"{entry.SourceName}: パース失敗のためスキップしました（{ex.Message}）。");
                }
            }

            return result;
        }

        /// <summary>指定学習者のセッションのみ読み込む。</summary>
        public SessionLoadResult LoadForLearner(string learnerId)
        {
            SessionLoadResult all = LoadAll();
            var result = new SessionLoadResult { Errors = all.Errors };

            foreach (SessionLogData session in all.Sessions)
            {
                if (session.participantId == learnerId)
                {
                    result.Sessions.Add(session);
                }
            }

            return result;
        }
    }
}
