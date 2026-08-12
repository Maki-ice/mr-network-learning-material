using System.Collections.Generic;
using UnityEngine;

namespace TryAR.ExerciseManage
{
    /// <summary>
    /// Applies the selected scenario to the exercise answer key.
    /// </summary>
    public class ScenarioAnswerKeyLoader : MonoBehaviour
    {
        public void LoadSelectedScenarioAnswerKey(List<NetworkExerciseManager.TargetConnection> answerKey)
        {
            if (answerKey == null)
            {
                Debug.LogWarning("[ScenarioAnswerKeyLoader] Answer key list is null.");
                return;
            }

            if (GameSceneManager.Instance == null)
            {
                Debug.LogWarning("[ScenarioAnswerKeyLoader] GameSceneManager not found. Using default answer key.");
                return;
            }

            ScenarioData scenario = GameSceneManager.Instance.CurrentScenario;
            if (scenario == null)
            {
                Debug.Log("[ScenarioAnswerKeyLoader] No scenario selected. Using default answer key.");
                return;
            }

            var loadedAnswerKey = new List<NetworkExerciseManager.TargetConnection>();

            if (scenario.HasStructuredDefinition)
            {
                LoadStructuredScenarioConnections(scenario, loadedAnswerKey);
                ApplyLoadedAnswerKey(scenario, answerKey, loadedAnswerKey, "structured");
                return;
            }

            if (scenario.AnswerKey == null || scenario.AnswerKey.Length == 0)
            {
                Debug.Log($"[ScenarioAnswerKeyLoader] Scenario '{scenario.ScenarioName}' has no answer key. Using default.");
                return;
            }

            foreach (TargetConnectionData data in scenario.AnswerKey)
            {
                if (ScenarioConnectionParser.TryConvert(data, out NetworkExerciseManager.TargetConnection target, out string errorMessage))
                {
                    loadedAnswerKey.Add(target);
                }
                else
                {
                    Debug.LogWarning($"[ScenarioAnswerKeyLoader] {errorMessage}");
                }
            }

            ApplyLoadedAnswerKey(scenario, answerKey, loadedAnswerKey, "legacy");
        }

        private void LoadStructuredScenarioConnections(
            ScenarioData scenario,
            List<NetworkExerciseManager.TargetConnection> answerKey)
        {
            Dictionary<string, ScenarioDeviceData> devicesById =
                ScenarioConnectionParser.BuildDeviceLookup(scenario.Devices);

            foreach (ScenarioConnectionDefinition data in scenario.Connections)
            {
                if (ScenarioConnectionParser.TryConvert(data, devicesById, out NetworkExerciseManager.TargetConnection target, out string errorMessage))
                {
                    answerKey.Add(target);
                }
                else
                {
                    Debug.LogWarning($"[ScenarioAnswerKeyLoader] {errorMessage}");
                }
            }

            Debug.Log(
                $"[ScenarioAnswerKeyLoader] Loaded {answerKey.Count} structured answer connections " +
                $"from scenario '{scenario.ScenarioName}' ({scenario.Devices.Length} devices).");
        }

        private void ApplyLoadedAnswerKey(
            ScenarioData scenario,
            List<NetworkExerciseManager.TargetConnection> answerKey,
            List<NetworkExerciseManager.TargetConnection> loadedAnswerKey,
            string sourceLabel)
        {
            if (loadedAnswerKey.Count == 0)
            {
                Debug.LogWarning(
                    $"[ScenarioAnswerKeyLoader] Scenario '{scenario.ScenarioName}' produced no valid {sourceLabel} answer connections. Using default answer key.");
                return;
            }

            answerKey.Clear();
            answerKey.AddRange(loadedAnswerKey);
            Debug.Log($"[ScenarioAnswerKeyLoader] Loaded {answerKey.Count} {sourceLabel} answer connections from scenario '{scenario.ScenarioName}'.");
        }
    }
}
