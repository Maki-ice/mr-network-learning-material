using System.Collections.Generic;
using TryAR.Learning;

namespace TryAR.ProblemGeneration
{
    /// <summary>
    /// AI 生成問題の検証（GENERATED_PROBLEM_SCHEMA §5 の4段階）。
    /// 不合格の問題は修復せず棄却する（ADR-4）。エラー文は再生成プロンプトへの
    /// フィードバックにそのまま使うため、何が悪いかを具体的に書く。
    /// </summary>
    public class GeneratedProblemValidator : IGeneratedProblemValidator
    {
        private const string SupportedMajorVersion = "1";
        private const int MaxConnections = 6;

        private static readonly string[] AllowedDeviceTypes = { "SC", "ONU", "Router", "PC" };
        private static readonly string[] AllowedCableTypes = { "LAN", "Optical" };

        /// <summary>ポートID → 装着可能な機器種別（GENERATED_PROBLEM_SCHEMA §5 ルール6）</summary>
        private static readonly Dictionary<string, string[]> PortToDeviceTypes =
            new Dictionary<string, string[]>
            {
                { "opticalfiber", new[] { "SC", "ONU" } },
                { "uni", new[] { "ONU" } },
                { "wan", new[] { "Router" } },
                { "lan1", new[] { "Router", "PC" } },
                { "lan2", new[] { "Router", "PC" } },
                { "lan3", new[] { "Router", "PC" } }
            };

        public ProblemValidationResult Validate(GeneratedProblemData problem, ConceptMapData conceptMap)
        {
            var result = new ProblemValidationResult();

            if (!ValidateSyntax(problem, result.Errors))
            {
                return result; // 構文段階で壊れていたら以降の検査は無意味
            }

            ValidateVocabulary(problem, conceptMap, result.Errors);
            ValidateStructure(problem, result.Errors);
            ValidatePhysicalAndTargets(problem, result.Errors);
            return result;
        }

        /// <summary>段階1: 構文（必須フィールド）。</summary>
        private static bool ValidateSyntax(GeneratedProblemData problem, List<string> errors)
        {
            if (problem == null)
            {
                errors.Add("問題データが null です。");
                return false;
            }

            if (string.IsNullOrEmpty(problem.schemaVersion) ||
                problem.schemaVersion.Split('.')[0] != SupportedMajorVersion)
            {
                errors.Add($"schemaVersion '{problem.schemaVersion}' は未対応です（1.x のみ）。");
            }

            if (string.IsNullOrEmpty(problem.problemId)) errors.Add("problemId が空です。");
            if (string.IsNullOrEmpty(problem.learnerId)) errors.Add("learnerId が空です。");
            if (string.IsNullOrEmpty(problem.problemText)) errors.Add("problemText が空です。");
            if (string.IsNullOrEmpty(problem.learningGoal)) errors.Add("learningGoal が空です。");
            if (problem.targetConcepts == null || problem.targetConcepts.Count == 0)
            {
                errors.Add("targetConcepts が空です（1〜3個必須）。");
            }
            else if (problem.targetConcepts.Count > 3)
            {
                errors.Add($"targetConcepts が {problem.targetConcepts.Count} 個あります（最大3個）。");
            }

            if (problem.scenario == null ||
                problem.scenario.devices == null || problem.scenario.devices.Count == 0 ||
                problem.scenario.connections == null || problem.scenario.connections.Count == 0)
            {
                errors.Add("scenario（devices / connections）が不足しています。");
                return false;
            }

            return errors.Count == 0;
        }

        /// <summary>段階2: 語彙。</summary>
        private static void ValidateVocabulary(
            GeneratedProblemData problem, ConceptMapData conceptMap, List<string> errors)
        {
            foreach (GeneratedDevice device in problem.scenario.devices)
            {
                if (!Contains(AllowedDeviceTypes, device.deviceType))
                {
                    errors.Add($"deviceType '{device.deviceType}' は使用不可です（SC/ONU/Router/PC のみ）。");
                }
            }

            foreach (GeneratedConnection conn in problem.scenario.connections)
            {
                if (!PortToDeviceTypes.ContainsKey(conn.portAId ?? ""))
                {
                    errors.Add($"portId '{conn.portAId}' は使用不可です。");
                }

                if (!PortToDeviceTypes.ContainsKey(conn.portBId ?? ""))
                {
                    errors.Add($"portId '{conn.portBId}' は使用不可です。");
                }

                if (!Contains(AllowedCableTypes, conn.cableType))
                {
                    errors.Add($"cableType '{conn.cableType}' は使用不可です（LAN/Optical のみ）。");
                }
            }

            if (problem.difficulty < 1 || problem.difficulty > 5)
            {
                errors.Add($"difficulty {problem.difficulty} は範囲外です（1〜5）。");
            }

            if (conceptMap != null)
            {
                foreach (string conceptId in problem.targetConcepts)
                {
                    if (conceptMap.FindConcept(conceptId) == null)
                    {
                        errors.Add($"targetConcepts の '{conceptId}' は概念マップに存在しません。");
                    }
                }

                foreach (string conceptId in problem.maintainConcepts ?? new List<string>())
                {
                    if (conceptMap.FindConcept(conceptId) == null)
                    {
                        errors.Add($"maintainConcepts の '{conceptId}' は概念マップに存在しません。");
                    }
                }
            }
        }

        /// <summary>段階3: 構成の整合。</summary>
        private static void ValidateStructure(GeneratedProblemData problem, List<string> errors)
        {
            var deviceTypeById = new Dictionary<string, string>();
            foreach (GeneratedDevice device in problem.scenario.devices)
            {
                if (string.IsNullOrEmpty(device.deviceId))
                {
                    errors.Add("deviceId が空の機器があります。");
                    continue;
                }

                if (deviceTypeById.ContainsKey(device.deviceId))
                {
                    errors.Add($"deviceId '{device.deviceId}' が重複しています。");
                    continue;
                }

                deviceTypeById[device.deviceId] = device.deviceType;
            }

            var usedPorts = new HashSet<string>();
            var connectionKeys = new HashSet<string>();

            foreach (GeneratedConnection conn in problem.scenario.connections)
            {
                if (!deviceTypeById.ContainsKey(conn.deviceAId ?? ""))
                {
                    errors.Add($"接続の deviceAId '{conn.deviceAId}' が devices に存在しません。");
                    continue;
                }

                if (!deviceTypeById.ContainsKey(conn.deviceBId ?? ""))
                {
                    errors.Add($"接続の deviceBId '{conn.deviceBId}' が devices に存在しません。");
                    continue;
                }

                if (conn.deviceAId == conn.deviceBId)
                {
                    errors.Add($"自己接続は禁止です（{conn.deviceAId}）。");
                    continue;
                }

                // ポートと機器種別の整合
                CheckPortCompatibility(deviceTypeById[conn.deviceAId], conn.deviceAId, conn.portAId, errors);
                CheckPortCompatibility(deviceTypeById[conn.deviceBId], conn.deviceBId, conn.portBId, errors);

                // ケーブルとポートの整合（Optical は opticalfiber 間のみ / LAN はそれ以外の許容ポート間のみ）
                bool bothOptical = conn.portAId == "opticalfiber" && conn.portBId == "opticalfiber";
                if (conn.cableType == "Optical" && !bothOptical)
                {
                    errors.Add($"Optical ケーブルは opticalfiber ポート間のみ使用可能です（{conn.portAId} - {conn.portBId}）。");
                }
                else if (conn.cableType == "LAN" && (conn.portAId == "opticalfiber" || conn.portBId == "opticalfiber"))
                {
                    errors.Add($"LAN ケーブルは opticalfiber ポートに接続できません（{conn.portAId} - {conn.portBId}）。");
                }

                // 同一ポートの多重使用
                if (!usedPorts.Add($"{conn.deviceAId}:{conn.portAId}"))
                {
                    errors.Add($"ポート {conn.deviceAId}:{conn.portAId} が複数の接続で使われています。");
                }

                if (!usedPorts.Add($"{conn.deviceBId}:{conn.portBId}"))
                {
                    errors.Add($"ポート {conn.deviceBId}:{conn.portBId} が複数の接続で使われています。");
                }

                // 重複接続（両端の組を正規化して比較）
                string endA = $"{conn.deviceAId}:{conn.portAId}";
                string endB = $"{conn.deviceBId}:{conn.portBId}";
                string key = string.CompareOrdinal(endA, endB) < 0 ? endA + "|" + endB : endB + "|" + endA;
                if (!connectionKeys.Add(key))
                {
                    errors.Add($"重複した接続があります（{endA} - {endB}）。");
                }
            }
        }

        private static void CheckPortCompatibility(
            string deviceType, string deviceId, string portId, List<string> errors)
        {
            if (!PortToDeviceTypes.TryGetValue(portId ?? "", out string[] allowed))
            {
                return; // 語彙エラーは段階2で報告済み
            }

            if (!Contains(allowed, deviceType))
            {
                errors.Add($"ポート '{portId}' は {deviceType}（{deviceId}）には存在しません。");
            }
        }

        /// <summary>段階4: 物理制約と出題妥当性。</summary>
        private static void ValidatePhysicalAndTargets(GeneratedProblemData problem, List<string> errors)
        {
            var typeCounts = new Dictionary<string, int>();
            foreach (GeneratedDevice device in problem.scenario.devices)
            {
                string type = device.deviceType ?? "";
                typeCounts[type] = typeCounts.TryGetValue(type, out int n) ? n + 1 : 1;
            }

            foreach (KeyValuePair<string, int> pair in typeCounts)
            {
                if (pair.Value > 1 && Contains(AllowedDeviceTypes, pair.Key))
                {
                    errors.Add($"deviceType '{pair.Key}' が {pair.Value} 台あります（MR 実機は各1台まで）。");
                }
            }

            int connCount = problem.scenario.connections.Count;
            if (connCount > MaxConnections)
            {
                errors.Add($"接続本数 {connCount} は上限 {MaxConnections} を超えています（実機ケーブルは6本）。");
            }

            foreach (string conceptId in problem.targetConcepts ?? new List<string>())
            {
                if (!TargetConceptAppears(problem, conceptId))
                {
                    errors.Add($"重点概念 '{conceptId}' がシナリオに現れていません。");
                }
            }
        }

        /// <summary>重点概念が問題構成に実際に現れるか（GENERATED_PROBLEM_SCHEMA §5 ルール10）。</summary>
        private static bool TargetConceptAppears(GeneratedProblemData problem, string conceptId)
        {
            switch (conceptId)
            {
                case "device.sc_role": return HasDeviceType(problem, "SC");
                case "device.onu_role": return HasDeviceType(problem, "ONU");
                case "device.router_role": return HasDeviceType(problem, "Router");
                case "device.pc_role": return HasDeviceType(problem, "PC");
                case "cable.optical_role": return HasCable(problem, "Optical");
                case "cable.lan_role": return HasCable(problem, "LAN");
                case "port.onu_optical": return HasPortOnDeviceType(problem, "ONU", "opticalfiber");
                case "port.onu_uni": return HasPortOnDeviceType(problem, "ONU", "uni");
                case "port.router_wan": return HasPortOnDeviceType(problem, "Router", "wan");
                case "port.router_lan":
                    return HasPortOnDeviceType(problem, "Router", "lan1") ||
                           HasPortOnDeviceType(problem, "Router", "lan2") ||
                           HasPortOnDeviceType(problem, "Router", "lan3");
                case "connection.sc_onu": return HasConnectionBetween(problem, "SC", "ONU");
                case "connection.onu_router": return HasConnectionBetween(problem, "ONU", "Router");
                case "connection.router_pc": return HasConnectionBetween(problem, "Router", "PC");
                case "topology.basic_home_network":
                    return HasDeviceType(problem, "SC") && HasDeviceType(problem, "ONU") &&
                           HasDeviceType(problem, "Router") && HasDeviceType(problem, "PC");
                default:
                    return false; // 未知の概念は「現れている」と判定できない
            }
        }

        private static bool HasDeviceType(GeneratedProblemData problem, string deviceType)
        {
            foreach (GeneratedDevice device in problem.scenario.devices)
            {
                if (device.deviceType == deviceType)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasCable(GeneratedProblemData problem, string cableType)
        {
            foreach (GeneratedConnection conn in problem.scenario.connections)
            {
                if (conn.cableType == cableType)
                {
                    return true;
                }
            }

            return false;
        }

        private static string GetDeviceType(GeneratedProblemData problem, string deviceId)
        {
            foreach (GeneratedDevice device in problem.scenario.devices)
            {
                if (device.deviceId == deviceId)
                {
                    return device.deviceType;
                }
            }

            return null;
        }

        private static bool HasPortOnDeviceType(GeneratedProblemData problem, string deviceType, string portId)
        {
            foreach (GeneratedConnection conn in problem.scenario.connections)
            {
                if (GetDeviceType(problem, conn.deviceAId) == deviceType && conn.portAId == portId)
                {
                    return true;
                }

                if (GetDeviceType(problem, conn.deviceBId) == deviceType && conn.portBId == portId)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasConnectionBetween(GeneratedProblemData problem, string typeA, string typeB)
        {
            foreach (GeneratedConnection conn in problem.scenario.connections)
            {
                string a = GetDeviceType(problem, conn.deviceAId);
                string b = GetDeviceType(problem, conn.deviceBId);
                if ((a == typeA && b == typeB) || (a == typeB && b == typeA))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool Contains(string[] values, string target)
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
