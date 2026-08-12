using System;
using System.Collections.Generic;
using TryAR.ExerciseManage;
using UnityEngine;

namespace TryAR.ProblemGeneration
{
    /// <summary>
    /// 検証済みの AI 生成問題（GeneratedProblemData）を ScenarioData インスタンスへ変換する。
    /// ScenarioData（Assembly-CSharp）に依存するため asmdef 側でなくここに置く（ADR-7）。
    /// アセットとしての保存はしない（ランタイム生成のみ）。
    /// **必ず GeneratedProblemValidator 合格後に呼ぶこと**（不正値は例外で停止する）。
    /// </summary>
    public static class GeneratedProblemConverter
    {
        /// <summary>生成問題に割り当てるシナリオIDの基点（静的シナリオと衝突しない帯域）</summary>
        public const int GENERATED_SCENARIO_ID_BASE = 9000;

        /// <summary>
        /// GeneratedProblemData → ScenarioData（構造化定義）へ変換する。
        /// </summary>
        /// <param name="problem">検証合格済みの生成問題</param>
        /// <param name="scenarioId">割当てるシナリオID。省略時は GENERATED_SCENARIO_ID_BASE</param>
        public static ScenarioData ToScenarioData(GeneratedProblemData problem, int scenarioId = GENERATED_SCENARIO_ID_BASE)
        {
            if (problem == null || problem.scenario == null)
            {
                throw new ArgumentNullException(nameof(problem), "生成問題が null です。検証を先に通してください。");
            }

            ScenarioData scenario = ScriptableObject.CreateInstance<ScenarioData>();
            scenario.name = problem.problemId;
            scenario.ScenarioId = scenarioId;
            scenario.ScenarioName = problem.problemId;
            scenario.Description = problem.problemText;
            scenario.Difficulty = Mathf.Clamp(problem.difficulty, 1, 5);
            scenario.DeviceCount = problem.scenario.devices.Count;

            scenario.Devices = ConvertDevices(problem.scenario.devices);
            scenario.Connections = ConvertConnections(problem.scenario.connections);
            scenario.Constraints = ConvertConstraints(problem);
            return scenario;
        }

        private static ScenarioDeviceData[] ConvertDevices(List<GeneratedDevice> devices)
        {
            var result = new ScenarioDeviceData[devices.Count];
            for (int i = 0; i < devices.Count; i++)
            {
                result[i] = new ScenarioDeviceData
                {
                    DeviceId = devices[i].deviceId,
                    DisplayName = devices[i].displayName,
                    DeviceType = ParseEnum<DeviceType>(devices[i].deviceType, "deviceType")
                };
            }

            return result;
        }

        private static ScenarioConnectionDefinition[] ConvertConnections(List<GeneratedConnection> connections)
        {
            var result = new ScenarioConnectionDefinition[connections.Count];
            for (int i = 0; i < connections.Count; i++)
            {
                result[i] = new ScenarioConnectionDefinition
                {
                    DeviceAId = connections[i].deviceAId,
                    PortAId = connections[i].portAId,
                    DeviceBId = connections[i].deviceBId,
                    PortBId = connections[i].portBId,
                    CableType = ParseEnum<CableType>(connections[i].cableType, "cableType")
                };
            }

            return result;
        }

        /// <summary>
        /// 生成問題の constraints をコピーし、学習目標と重点概念を制約として追記する
        /// （ヒント生成・難易度制御が ScenarioData 側から参照できるようにする。F2 §4）。
        /// </summary>
        private static ScenarioConstraintData[] ConvertConstraints(GeneratedProblemData problem)
        {
            var result = new List<ScenarioConstraintData>();

            foreach (GeneratedConstraint constraint in problem.scenario.constraints ?? new List<GeneratedConstraint>())
            {
                result.Add(new ScenarioConstraintData
                {
                    ConstraintId = constraint.constraintId,
                    ConstraintType = constraint.constraintType,
                    Description = constraint.description
                });
            }

            result.Add(new ScenarioConstraintData
            {
                ConstraintId = "generated_learning_goal",
                ConstraintType = "learning_goal",
                Description = problem.learningGoal
            });

            result.Add(new ScenarioConstraintData
            {
                ConstraintId = "generated_target_concepts",
                ConstraintType = "target_concept",
                Description = string.Join(", ", problem.targetConcepts ?? new List<string>())
            });

            return result.ToArray();
        }

        private static TEnum ParseEnum<TEnum>(string value, string fieldName) where TEnum : struct
        {
            if (Enum.TryParse(value, false, out TEnum parsed))
            {
                return parsed;
            }

            throw new ArgumentException($"{fieldName} '{value}' を {typeof(TEnum).Name} に変換できません。検証を先に通してください。");
        }
    }
}
