using System.Collections.Generic;
using TryAR.ProblemGeneration;

/// <summary>
/// TryAR.ProblemGeneration テスト共通のフィクスチャ。
/// CreateValidProblem は GENERATED_PROBLEM_SCHEMA §5 の全検証を通る標準構成
/// （SC—ONU 光 / ONU—Router WAN / Router—PC の3接続）を返す。
/// </summary>
public static class ProblemGenerationTestData
{
    public static GeneratedProblemData CreateValidProblem()
    {
        return new GeneratedProblemData
        {
            schemaVersion = "1.0",
            problemId = "gen_20260705_120000_P003_01",
            generatedAt = "2026-07-05 12:00:00",
            learnerId = "P003",
            targetConcepts = new List<string> { "port.router_wan", "port.router_lan" },
            maintainConcepts = new List<string> { "cable.lan_role" },
            difficulty = 2,
            problemText = "家のネットワークを完成させましょう。",
            learningGoal = "ルーターのWANとLANの区別ができる。",
            plantUml = "@startuml\n@enduml",
            scenario = new GeneratedScenario
            {
                devices = new List<GeneratedDevice>
                {
                    new GeneratedDevice { deviceId = "sc_1", displayName = "光コンセント", deviceType = "SC" },
                    new GeneratedDevice { deviceId = "onu_1", displayName = "ONU", deviceType = "ONU" },
                    new GeneratedDevice { deviceId = "router_1", displayName = "ルーター", deviceType = "Router" },
                    new GeneratedDevice { deviceId = "pc_1", displayName = "パソコン", deviceType = "PC" }
                },
                connections = new List<GeneratedConnection>
                {
                    new GeneratedConnection { deviceAId = "sc_1", portAId = "opticalfiber", deviceBId = "onu_1", portBId = "opticalfiber", cableType = "Optical" },
                    new GeneratedConnection { deviceAId = "onu_1", portAId = "uni", deviceBId = "router_1", portBId = "wan", cableType = "LAN" },
                    new GeneratedConnection { deviceAId = "router_1", portAId = "lan1", deviceBId = "pc_1", portBId = "lan1", cableType = "LAN" }
                },
                constraints = new List<GeneratedConstraint>
                {
                    new GeneratedConstraint { constraintId = "c1", constraintType = "learning_goal", description = "WAN/LANの区別" }
                }
            }
        };
    }
}
