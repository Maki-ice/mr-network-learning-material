using System;
using System.Collections.Generic;

namespace TryAR.Learning
{
    /// <summary>
    /// 概念マップ（docs/specifications/CONCEPT_MAP_SCHEMA.md v1.0）のメモリ表現。
    /// JSON との対応のため public フィールド名はスキーマの camelCase に一致させている。
    /// </summary>
    [Serializable]
    public class ConceptMapData
    {
        public string schemaVersion;
        public string mapId;
        public string displayName;
        public string description;
        public List<ConceptNode> concepts = new List<ConceptNode>();
        public List<PrerequisiteEdge> prerequisites = new List<PrerequisiteEdge>();

        /// <summary>概念IDからノードを引く。見つからなければ null。</summary>
        public ConceptNode FindConcept(string conceptId)
        {
            if (string.IsNullOrEmpty(conceptId))
            {
                return null;
            }

            foreach (ConceptNode node in concepts)
            {
                if (node.conceptId == conceptId)
                {
                    return node;
                }
            }

            return null;
        }

        /// <summary>指定概念の直接の前提概念ID一覧を返す（from → to の from 側）。</summary>
        public List<string> GetPrerequisiteConceptIds(string conceptId)
        {
            var result = new List<string>();
            foreach (PrerequisiteEdge edge in prerequisites)
            {
                if (edge.to == conceptId && !result.Contains(edge.from))
                {
                    result.Add(edge.from);
                }
            }

            return result;
        }
    }

    /// <summary>概念ノード（CONCEPT_MAP_SCHEMA §3）。</summary>
    [Serializable]
    public class ConceptNode
    {
        public string conceptId;
        public string label;
        public string description;
        public string category;
        public bool observable;
        public List<string> relatedErrorTypes = new List<string>();
    }

    /// <summary>前提関係エッジ（CONCEPT_MAP_SCHEMA §4）。from が先に理解しているべき側。</summary>
    [Serializable]
    public class PrerequisiteEdge
    {
        public string from;
        public string to;
    }
}
