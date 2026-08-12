using System.Collections.Generic;
using TryAR.Learning;

namespace TryAR.ProblemGeneration
{
    /// <summary>ProblemGenerationPolicy の調整パラメータ（v0 の既定値付き）。</summary>
    public class ProblemGenerationPolicySettings
    {
        /// <summary>この値未満の理解度を「弱概念」とみなす</summary>
        public float WeakThreshold = 0.5f;

        /// <summary>この値以上の理解度の前提概念を「維持する概念」に入れる</summary>
        public float MaintainThreshold = 0.5f;

        /// <summary>重点概念の最大数</summary>
        public int MaxTargetConcepts = 3;

        /// <summary>生成する正解接続の本数</summary>
        public int ConnectionCount = 3;
    }

    /// <summary>
    /// 学習者モデルと概念マップから問題生成条件を組み立てる（future_plan §6 の処理の中段）。
    /// v0 の方針: observable な概念のうち観測実績（evidenceCount ≥ 1）があり理解度が閾値未満の
    /// ものを弱概念として理解度昇順に選ぶ。弱概念が無ければ理解度が低い順に探索的に出題する。
    /// </summary>
    public class ProblemGenerationPolicy
    {
        /// <summary>生成条件を組み立てる。</summary>
        /// <param name="state">学習者の理解度</param>
        /// <param name="map">概念マップ（検証済みのもの）</param>
        /// <param name="settings">調整パラメータ。null なら v0 既定値</param>
        public GenerationRequest BuildRequest(
            KnowledgeState state,
            ConceptMapData map,
            ProblemGenerationPolicySettings settings = null)
        {
            settings = settings ?? new ProblemGenerationPolicySettings();

            List<ConceptNode> observables = CollectObservableConcepts(map);
            SortByMasteryAscending(observables, state);

            List<string> targets = SelectTargetConcepts(observables, state, settings);
            List<string> maintains = SelectMaintainConcepts(targets, state, map, settings);

            return new GenerationRequest
            {
                learnerId = state.learnerId,
                mapId = map.mapId,
                targetConceptIds = targets,
                maintainConceptIds = maintains,
                difficulty = DetermineDifficulty(targets, state),
                connectionCount = settings.ConnectionCount
            };
        }

        private static List<ConceptNode> CollectObservableConcepts(ConceptMapData map)
        {
            var result = new List<ConceptNode>();
            foreach (ConceptNode node in map.concepts)
            {
                if (node.observable)
                {
                    result.Add(node);
                }
            }

            return result;
        }

        /// <summary>理解度昇順（同値は観測数昇順→概念ID順）で並べ、選択を決定的にする。</summary>
        private static void SortByMasteryAscending(List<ConceptNode> concepts, KnowledgeState state)
        {
            concepts.Sort((a, b) =>
            {
                int byMastery = state.GetMastery(a.conceptId).CompareTo(state.GetMastery(b.conceptId));
                if (byMastery != 0)
                {
                    return byMastery;
                }

                int byEvidence = state.GetEvidenceCount(a.conceptId).CompareTo(state.GetEvidenceCount(b.conceptId));
                if (byEvidence != 0)
                {
                    return byEvidence;
                }

                return string.CompareOrdinal(a.conceptId, b.conceptId);
            });
        }

        private static List<string> SelectTargetConcepts(
            List<ConceptNode> sortedObservables,
            KnowledgeState state,
            ProblemGenerationPolicySettings settings)
        {
            var weak = new List<string>();
            foreach (ConceptNode node in sortedObservables)
            {
                if (state.GetEvidenceCount(node.conceptId) >= 1 &&
                    state.GetMastery(node.conceptId) < settings.WeakThreshold)
                {
                    weak.Add(node.conceptId);
                    if (weak.Count >= settings.MaxTargetConcepts)
                    {
                        return weak;
                    }
                }
            }

            if (weak.Count > 0)
            {
                return weak;
            }

            // 弱概念が無い場合の v0 フォールバック: 理解度が低い順に探索的に出題する
            var fallback = new List<string>();
            foreach (ConceptNode node in sortedObservables)
            {
                fallback.Add(node.conceptId);
                if (fallback.Count >= settings.MaxTargetConcepts)
                {
                    break;
                }
            }

            return fallback;
        }

        /// <summary>重点概念の前提概念のうち、十分に理解できているものを「維持する概念」にする。</summary>
        private static List<string> SelectMaintainConcepts(
            List<string> targets,
            KnowledgeState state,
            ConceptMapData map,
            ProblemGenerationPolicySettings settings)
        {
            var maintains = new List<string>();
            foreach (string target in targets)
            {
                foreach (string prerequisite in map.GetPrerequisiteConceptIds(target))
                {
                    if (targets.Contains(prerequisite) || maintains.Contains(prerequisite))
                    {
                        continue;
                    }

                    if (state.GetMastery(prerequisite) >= settings.MaintainThreshold)
                    {
                        maintains.Add(prerequisite);
                    }
                }
            }

            return maintains;
        }

        /// <summary>v0 の難易度決定: 最弱概念の理解度 0.3 未満 → 1、0.5 未満 → 2、それ以外 → 3。</summary>
        private static int DetermineDifficulty(List<string> targets, KnowledgeState state)
        {
            float weakest = 1f;
            foreach (string target in targets)
            {
                float mastery = state.GetMastery(target);
                if (mastery < weakest)
                {
                    weakest = mastery;
                }
            }

            if (weakest < 0.3f)
            {
                return 1;
            }

            return weakest < 0.5f ? 2 : 3;
        }
    }
}
