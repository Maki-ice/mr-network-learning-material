using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

namespace TryAR.Learning
{
    /// <summary>KnowledgeStateStore.Load の結果。Warnings は続行可能な異常の記録。</summary>
    public class KnowledgeStateLoadResult
    {
        public KnowledgeState State;
        public List<string> Warnings = new List<string>();

        /// <summary>ファイルが無い・破損などで新規状態から開始した場合 true。</summary>
        public bool IsFreshState;
    }

    /// <summary>
    /// KnowledgeState の JSON 永続化（KNOWLEDGE_STATE_SCHEMA §6）。
    /// 保存先ディレクトリはコンストラクタ注入（実機は persistentDataPath/LearnerModel、テストは一時フォルダ）。
    /// </summary>
    public class KnowledgeStateStore
    {
        private readonly string _directory;
        private const string SupportedMajorVersion = "1";

        public KnowledgeStateStore(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory))
            {
                throw new ArgumentException("directory が空です。", nameof(directory));
            }

            _directory = directory;
        }

        /// <summary>学習者IDに対応する保存ファイルのフルパス。</summary>
        public string GetFilePath(string learnerId)
        {
            return Path.Combine(_directory, $"{learnerId}.json");
        }

        /// <summary>
        /// 学習者の KnowledgeState を読み込む。ファイルが無ければ新規状態を返す。
        /// 破損 JSON は .corrupt にリネーム退避し、新規状態から開始する（上書き保存しない）。
        /// </summary>
        /// <param name="learnerId">学習者ID（participantId と同一体系）</param>
        /// <param name="mapId">依拠する概念マップID（新規作成時に設定）</param>
        /// <param name="now">現在時刻 yyyy-MM-dd HH:mm:ss（新規作成時の createdAt に使用)</param>
        public KnowledgeStateLoadResult Load(string learnerId, string mapId, string now)
        {
            var result = new KnowledgeStateLoadResult();
            string path = GetFilePath(learnerId);

            if (!File.Exists(path))
            {
                result.State = CreateFresh(learnerId, mapId, now);
                result.IsFreshState = true;
                return result;
            }

            KnowledgeState state = null;
            try
            {
                state = JsonConvert.DeserializeObject<KnowledgeState>(File.ReadAllText(path));
            }
            catch (Exception ex)
            {
                result.Warnings.Add($"JSON パース失敗: {ex.Message}");
            }

            if (state == null ||
                string.IsNullOrEmpty(state.schemaVersion) ||
                state.schemaVersion.Split('.')[0] != SupportedMajorVersion)
            {
                if (state != null)
                {
                    result.Warnings.Add($"schemaVersion '{state.schemaVersion}' は未対応です。");
                }

                QuarantineCorruptFile(path, result.Warnings);
                result.State = CreateFresh(learnerId, mapId, now);
                result.IsFreshState = true;
                return result;
            }

            ClampMasteryValues(state, result.Warnings);
            EnsureCollections(state);
            result.State = state;
            return result;
        }

        /// <summary>KnowledgeState を JSON として保存する（ディレクトリは自動作成）。</summary>
        public void Save(KnowledgeState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            Directory.CreateDirectory(_directory);
            string json = JsonConvert.SerializeObject(state, Formatting.Indented);
            File.WriteAllText(GetFilePath(state.learnerId), json);
        }

        private static KnowledgeState CreateFresh(string learnerId, string mapId, string now)
        {
            return new KnowledgeState
            {
                learnerId = learnerId,
                mapId = mapId,
                createdAt = now,
                updatedAt = now
            };
        }

        private static void QuarantineCorruptFile(string path, List<string> warnings)
        {
            try
            {
                string quarantinePath = path + ".corrupt";
                if (File.Exists(quarantinePath))
                {
                    File.Delete(quarantinePath);
                }

                File.Move(path, quarantinePath);
                warnings.Add($"破損ファイルを退避しました: {quarantinePath}");
            }
            catch (Exception ex)
            {
                warnings.Add($"破損ファイルの退避に失敗: {ex.Message}");
            }
        }

        private static void ClampMasteryValues(KnowledgeState state, List<string> warnings)
        {
            if (state.conceptMastery == null)
            {
                return;
            }

            foreach (KeyValuePair<string, ConceptMastery> pair in state.conceptMastery)
            {
                if (pair.Value == null)
                {
                    continue;
                }

                if (pair.Value.mastery < 0f || pair.Value.mastery > 1f)
                {
                    warnings.Add($"概念 '{pair.Key}' の mastery {pair.Value.mastery} を 0〜1 にクランプしました。");
                    pair.Value.mastery = KnowledgeState.Clamp01(pair.Value.mastery);
                }
            }
        }

        private static void EnsureCollections(KnowledgeState state)
        {
            if (state.processedSessionIds == null)
            {
                state.processedSessionIds = new List<string>();
            }

            if (state.conceptMastery == null)
            {
                state.conceptMastery = new Dictionary<string, ConceptMastery>();
            }
        }
    }
}
