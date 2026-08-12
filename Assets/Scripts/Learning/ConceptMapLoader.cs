using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Newtonsoft.Json;

namespace TryAR.Learning
{
    /// <summary>ConceptMapLoader.Load の結果。失敗時は Errors に理由が入る。</summary>
    public class ConceptMapLoadResult
    {
        public bool IsValid => Errors.Count == 0 && Map != null;
        public ConceptMapData Map;
        public List<string> Errors = new List<string>();
    }

    /// <summary>
    /// 概念マップ JSON の読み込みと検証（CONCEPT_MAP_SCHEMA §7）。
    /// 概念ID・誤りタイプの許容語彙は呼び出し側（Assembly-CSharp のアダプタ層）が
    /// NetworkDefinitions.cs の実装値を注入する。純粋 C# のためこのアセンブリからは参照しない。
    /// </summary>
    public static class ConceptMapLoader
    {
        private static readonly Regex ConceptIdPattern = new Regex(@"^[a-z]+\.[a-z0-9_]+$");
        private const string SupportedMajorVersion = "1";

        /// <summary>概念マップを JSON 文字列に変換する（ツール・テスト用）。</summary>
        public static string ToJson(ConceptMapData map)
        {
            return JsonConvert.SerializeObject(map, Formatting.Indented);
        }

        /// <summary>
        /// JSON 文字列を概念マップとして読み込み、スキーマ検証する。
        /// </summary>
        /// <param name="json">概念マップ JSON 全文</param>
        /// <param name="allowedObservableConceptIds">observable: true を許す概念ID（ログ実装済み語彙）。null なら検査省略</param>
        /// <param name="allowedErrorTypes">relatedErrorTypes に許す誤りタイプ。null なら検査省略</param>
        public static ConceptMapLoadResult Load(
            string json,
            IReadOnlyCollection<string> allowedObservableConceptIds = null,
            IReadOnlyCollection<string> allowedErrorTypes = null)
        {
            var result = new ConceptMapLoadResult();

            if (string.IsNullOrWhiteSpace(json))
            {
                result.Errors.Add("JSON が空です。");
                return result;
            }

            ConceptMapData map;
            try
            {
                map = JsonConvert.DeserializeObject<ConceptMapData>(json);
            }
            catch (Exception ex)
            {
                result.Errors.Add($"JSON のパースに失敗: {ex.Message}");
                return result;
            }

            if (map == null)
            {
                result.Errors.Add("JSON のパース結果が null です。");
                return result;
            }

            ValidateVersion(map, result.Errors);
            ValidateConcepts(map, allowedObservableConceptIds, allowedErrorTypes, result.Errors);
            ValidatePrerequisites(map, result.Errors);

            if (result.Errors.Count == 0)
            {
                result.Map = map;
            }

            return result;
        }

        private static void ValidateVersion(ConceptMapData map, List<string> errors)
        {
            if (string.IsNullOrEmpty(map.schemaVersion) ||
                map.schemaVersion.Split('.')[0] != SupportedMajorVersion)
            {
                errors.Add($"schemaVersion '{map.schemaVersion}' は未対応（メジャー {SupportedMajorVersion} のみ対応）。");
            }

            if (string.IsNullOrEmpty(map.mapId))
            {
                errors.Add("mapId が空です。");
            }
        }

        private static void ValidateConcepts(
            ConceptMapData map,
            IReadOnlyCollection<string> allowedObservableConceptIds,
            IReadOnlyCollection<string> allowedErrorTypes,
            List<string> errors)
        {
            if (map.concepts == null || map.concepts.Count == 0)
            {
                errors.Add("concepts が空です（1件以上必須）。");
                return;
            }

            var seenIds = new HashSet<string>();
            foreach (ConceptNode node in map.concepts)
            {
                if (string.IsNullOrEmpty(node.conceptId))
                {
                    errors.Add("conceptId が空の概念があります。");
                    continue;
                }

                if (!seenIds.Add(node.conceptId))
                {
                    errors.Add($"conceptId '{node.conceptId}' が重複しています。");
                }

                if (!ConceptIdPattern.IsMatch(node.conceptId))
                {
                    errors.Add($"conceptId '{node.conceptId}' が形式 ^[a-z]+\\.[a-z0-9_]+$ に一致しません。");
                }
                else
                {
                    string prefix = node.conceptId.Split('.')[0];
                    if (node.category != prefix)
                    {
                        errors.Add($"概念 '{node.conceptId}' の category '{node.category}' が ID の接頭辞 '{prefix}' と一致しません。");
                    }
                }

                if (node.observable &&
                    allowedObservableConceptIds != null &&
                    !ContainsValue(allowedObservableConceptIds, node.conceptId))
                {
                    errors.Add($"概念 '{node.conceptId}' は observable: true ですがログ実装済み語彙に含まれません。");
                }

                if (node.relatedErrorTypes != null && allowedErrorTypes != null)
                {
                    foreach (string errorType in node.relatedErrorTypes)
                    {
                        if (!ContainsValue(allowedErrorTypes, errorType))
                        {
                            errors.Add($"概念 '{node.conceptId}' の誤りタイプ '{errorType}' は許容語彙に含まれません。");
                        }
                    }
                }
            }
        }

        private static void ValidatePrerequisites(ConceptMapData map, List<string> errors)
        {
            if (map.prerequisites == null || map.concepts == null)
            {
                return;
            }

            var conceptIds = new HashSet<string>();
            foreach (ConceptNode node in map.concepts)
            {
                if (!string.IsNullOrEmpty(node.conceptId))
                {
                    conceptIds.Add(node.conceptId);
                }
            }

            foreach (PrerequisiteEdge edge in map.prerequisites)
            {
                if (!conceptIds.Contains(edge.from))
                {
                    errors.Add($"prerequisites の from '{edge.from}' が concepts に存在しません。");
                }

                if (!conceptIds.Contains(edge.to))
                {
                    errors.Add($"prerequisites の to '{edge.to}' が concepts に存在しません。");
                }

                if (!string.IsNullOrEmpty(edge.from) && edge.from == edge.to)
                {
                    errors.Add($"自己ループ '{edge.from}' → '{edge.to}' は禁止です。");
                }
            }

            if (HasCycle(map, conceptIds))
            {
                errors.Add("prerequisites に循環があります（DAG 必須）。");
            }
        }

        /// <summary>Kahn のトポロジカルソートで循環を検出する。</summary>
        private static bool HasCycle(ConceptMapData map, HashSet<string> conceptIds)
        {
            var inDegree = new Dictionary<string, int>();
            var outgoing = new Dictionary<string, List<string>>();
            foreach (string id in conceptIds)
            {
                inDegree[id] = 0;
                outgoing[id] = new List<string>();
            }

            foreach (PrerequisiteEdge edge in map.prerequisites)
            {
                if (!conceptIds.Contains(edge.from) || !conceptIds.Contains(edge.to) || edge.from == edge.to)
                {
                    continue;
                }

                outgoing[edge.from].Add(edge.to);
                inDegree[edge.to]++;
            }

            var queue = new Queue<string>();
            foreach (KeyValuePair<string, int> pair in inDegree)
            {
                if (pair.Value == 0)
                {
                    queue.Enqueue(pair.Key);
                }
            }

            int visited = 0;
            while (queue.Count > 0)
            {
                string current = queue.Dequeue();
                visited++;
                foreach (string next in outgoing[current])
                {
                    inDegree[next]--;
                    if (inDegree[next] == 0)
                    {
                        queue.Enqueue(next);
                    }
                }
            }

            return visited != conceptIds.Count;
        }

        private static bool ContainsValue(IReadOnlyCollection<string> values, string target)
        {
            foreach (string value in values)
            {
                if (value == target)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
