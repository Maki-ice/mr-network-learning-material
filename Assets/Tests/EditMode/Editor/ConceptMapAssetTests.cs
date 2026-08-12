using System.IO;
using NUnit.Framework;
using TryAR.Learning;
using UnityEngine;

/// <summary>
/// StreamingAssets に配置された概念マップ実データ（concept_map_v0_1.json）の常時検証。
/// マップを編集したら必ずこのテストを回すこと（スキーマ違反・循環・語彙ずれを検出する）。
/// </summary>
public class ConceptMapAssetTests
{
    private static string AssetPath =>
        Path.Combine(Application.streamingAssetsPath, "AdaptiveGeneration", "concept_map_v0_1.json");

    private ConceptMapLoadResult LoadAsset()
    {
        Assert.IsTrue(File.Exists(AssetPath), $"概念マップが存在すること: {AssetPath}");
        return ConceptMapLoader.Load(
            File.ReadAllText(AssetPath),
            LearningTestData.AllowedConceptIds,
            LearningTestData.AllowedErrorTypes);
    }

    [Test]
    public void ConceptMapV01_PassesSchemaValidation()
    {
        ConceptMapLoadResult result = LoadAsset();

        Assert.IsTrue(result.IsValid, string.Join(" / ", result.Errors));
        Assert.AreEqual("home_network_v0_1", result.Map.mapId);
    }

    [Test]
    public void ConceptMapV01_ContainsAllObservableVocabulary()
    {
        ConceptMapLoadResult result = LoadAsset();
        Assert.IsTrue(result.IsValid, string.Join(" / ", result.Errors));

        // ログ実装済みの10概念がすべて observable: true で存在すること
        foreach (string conceptId in LearningTestData.AllowedConceptIds)
        {
            ConceptNode node = result.Map.FindConcept(conceptId);
            Assert.NotNull(node, $"概念 {conceptId} が存在すること");
            Assert.IsTrue(node.observable, $"概念 {conceptId} は observable: true であること");
        }
    }

    [Test]
    public void ConceptMapV01_AllConceptsReachTopology()
    {
        // 全概念が前提関係をたどって topology.basic_home_network に到達できること（孤立概念の検出）
        ConceptMapLoadResult result = LoadAsset();
        Assert.IsTrue(result.IsValid, string.Join(" / ", result.Errors));

        const string goal = "topology.basic_home_network";
        foreach (ConceptNode node in result.Map.concepts)
        {
            if (node.conceptId == goal)
            {
                continue;
            }

            Assert.IsTrue(
                CanReach(result.Map, node.conceptId, goal),
                $"{node.conceptId} から {goal} に到達できること");
        }
    }

    private static bool CanReach(ConceptMapData map, string from, string goal)
    {
        var visited = new System.Collections.Generic.HashSet<string>();
        var stack = new System.Collections.Generic.Stack<string>();
        stack.Push(from);

        while (stack.Count > 0)
        {
            string current = stack.Pop();
            if (current == goal)
            {
                return true;
            }

            if (!visited.Add(current))
            {
                continue;
            }

            foreach (PrerequisiteEdge edge in map.prerequisites)
            {
                if (edge.from == current)
                {
                    stack.Push(edge.to);
                }
            }
        }

        return false;
    }
}
