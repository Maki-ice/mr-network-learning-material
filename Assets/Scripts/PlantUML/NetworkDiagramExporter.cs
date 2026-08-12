using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace TryAR.PlantUML
{
    /// <summary>
    /// Generates PlantUML object diagrams and optionally saves them to disk.
    /// </summary>
    public class NetworkDiagramExporter : MonoBehaviour
    {
        [Header("Diagram Size Settings")]
        [Tooltip("Maximum diagram width in pixels.")]
        [SerializeField] private int _diagramWidth = 400;

        [Tooltip("Maximum diagram height in pixels.")]
        [SerializeField] private int _diagramHeight = 300;

        public void ExportToUML(
            List<NetworkDeviceIdentity> allDevices,
            List<NetworkExerciseManager.CurrentConnection> connections)
        {
            ExportToUML(allDevices, connections, new List<NetworkExerciseManager.PartialConnection>());
        }

        /// <summary>
        /// Exports a diagram including partial cable connections.
        /// </summary>
        public void ExportToUML(
            List<NetworkDeviceIdentity> allDevices,
            List<NetworkExerciseManager.CurrentConnection> connections,
            List<NetworkExerciseManager.PartialConnection> partialConnections)
        {
            float codeGenStartTime = Time.realtimeSinceStartup;
            string umlCode = GeneratePlantUMLText(allDevices, connections, partialConnections);
            float codeGenTime = Time.realtimeSinceStartup - codeGenStartTime;

            Debug.Log($"<color=yellow>--- Generated Object Diagram (Code gen: {codeGenTime:F3}s) ---</color>\n{umlCode}");
            SaveToFile(umlCode);
        }

        /// <summary>
        /// Returns PlantUML code for the current network state.
        /// </summary>
        public string GetPlantUMLCode(
            List<NetworkDeviceIdentity> allDevices,
            List<NetworkExerciseManager.CurrentConnection> connections)
        {
            return GeneratePlantUMLText(
                allDevices,
                connections,
                new List<NetworkExerciseManager.PartialConnection>());
        }

        private string GeneratePlantUMLText(
            List<NetworkDeviceIdentity> allDevices,
            List<NetworkExerciseManager.CurrentConnection> connections,
            List<NetworkExerciseManager.PartialConnection> partialConnections)
        {
            StringBuilder sb = new StringBuilder();
            AppendDiagramHeader(sb, "Current Connections");

            foreach (NetworkDeviceIdentity device in allDevices)
            {
                if (device == null)
                {
                    continue;
                }

                string devAlias = MakeSafeAlias(device.deviceName);
                AppendDeviceObject(sb, device.deviceName, devAlias, device.deviceType.ToString());
            }

            if (partialConnections.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("object \"?\" as UnconnectedEnd #LightGray {");
                sb.AppendLine("  Status = Open");
                sb.AppendLine("}");
            }

            sb.AppendLine();

            foreach (NetworkExerciseManager.CurrentConnection conn in connections)
            {
                if (conn.portA == null || conn.portB == null)
                {
                    continue;
                }

                string devAliasA = MakeSafeAlias(conn.portA.parentDeviceName);
                string devAliasB = MakeSafeAlias(conn.portB.parentDeviceName);
                AppendConnectionLine(sb, devAliasA, devAliasB, FormatCurrentConnectionLabel(conn));
            }

            foreach (NetworkExerciseManager.PartialConnection partial in partialConnections)
            {
                if (partial.connectedPort == null)
                {
                    continue;
                }

                string devAlias = MakeSafeAlias(partial.connectedPort.parentDeviceName);
                string label = "open";
                sb.AppendLine($"{devAlias} .. UnconnectedEnd : {label}");
            }

            if (connections.Count == 0 && partialConnections.Count == 0)
            {
                sb.AppendLine("note as N1");
                sb.AppendLine("  No connections");
                sb.AppendLine("end note");
            }

            AppendDiagramFooter(sb);
            return sb.ToString();
        }

        private void SaveToFile(string content)
        {
            try
            {
                string fileName = $"ObjectDiagram_{DateTime.Now:yyyyMMdd_HHmmss}.txt";
                string folderPath;

#if UNITY_EDITOR
                folderPath = Path.Combine(Application.streamingAssetsPath, "UMLDiagrams");
#else
                folderPath = Path.Combine(Application.persistentDataPath, "UMLDiagrams");
#endif

                if (!Directory.Exists(folderPath))
                {
                    Directory.CreateDirectory(folderPath);
                }

                string fullPath = Path.Combine(folderPath, fileName);
                File.WriteAllText(fullPath, content, Encoding.UTF8);

                Debug.Log($"<color=green>Saved diagram: {fullPath}</color>");

#if UNITY_EDITOR
                UnityEditor.AssetDatabase.Refresh();
#endif
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to save diagram: {e.Message}");
            }
        }

        /// <summary>
        /// Returns PlantUML code for the answer key diagram.
        /// </summary>
        public string GetAnswerKeyPlantUMLCode(List<NetworkExerciseManager.TargetConnection> answerKey)
        {
            if (answerKey == null || answerKey.Count == 0)
            {
                return "// No answer key data.";
            }

            StringBuilder sb = new StringBuilder();
            AppendDiagramHeader(sb, "Answer Key");

            List<string> usedDeviceNames = new List<string>();
            foreach (NetworkExerciseManager.TargetConnection conn in answerKey)
            {
                AddIfMissing(usedDeviceNames, conn.device1.ToString());
                AddIfMissing(usedDeviceNames, conn.device2.ToString());
            }

            foreach (string deviceName in usedDeviceNames)
            {
                string devAlias = MakeSafeAlias(deviceName);
                AppendDeviceObject(sb, deviceName, devAlias, deviceName);
            }

            sb.AppendLine();

            foreach (NetworkExerciseManager.TargetConnection conn in answerKey)
            {
                string devAliasA = MakeSafeAlias(conn.device1.ToString());
                string devAliasB = MakeSafeAlias(conn.device2.ToString());
                AppendConnectionLine(sb, devAliasA, devAliasB, FormatTargetConnectionLabel(conn));
            }

            AppendDiagramFooter(sb);
            return sb.ToString();
        }

        private void AppendDiagramHeader(StringBuilder sb, string title = null)
        {
            sb.AppendLine("@startuml");
            sb.AppendLine($"scale max {_diagramWidth}x{_diagramHeight}");
            sb.AppendLine("left to right direction");
            sb.AppendLine("skinparam backgroundColor white");
            sb.AppendLine("skinparam shadowing false");
            sb.AppendLine("skinparam defaultFontName Arial");
            sb.AppendLine("skinparam defaultFontColor black");
            sb.AppendLine("skinparam ArrowColor black");
            sb.AppendLine("skinparam linetype ortho");
            sb.AppendLine("skinparam nodesep 35");
            sb.AppendLine("skinparam ranksep 30");
            sb.AppendLine("skinparam defaultFontSize 16");
            sb.AppendLine("skinparam rectangleFontSize 16");
            sb.AppendLine("skinparam rectangle {");
            sb.AppendLine("  BackgroundColor white");
            sb.AppendLine("  BorderColor black");
            sb.AppendLine("  FontColor black");
            sb.AppendLine("}");

            sb.AppendLine();
        }

        private void AppendDiagramFooter(StringBuilder sb)
        {
            sb.AppendLine("@enduml");
        }

        private void AppendDeviceObject(StringBuilder sb, string displayName, string alias, string deviceTypeLabel)
        {
            sb.AppendLine($"object \"{displayName}\" as {alias} {{");
            sb.AppendLine($"  Ports = {FormatDevicePorts(displayName)}");
            sb.AppendLine("}");
        }

        private string FormatDevicePorts(string displayName)
        {
            DeviceType deviceType = ParseDeviceType(displayName);
            switch (deviceType)
            {
                case DeviceType.SC:
                    return "Optical";
                case DeviceType.ONU:
                    return "Optical, UNI";
                case DeviceType.Router:
                    return "WAN, LAN1-LAN3";
                case DeviceType.PC:
                    return "LAN";
                default:
                    return "-";
            }
        }

        private DeviceType ParseDeviceType(string displayName)
        {
            if (string.IsNullOrWhiteSpace(displayName))
            {
                return DeviceType.None;
            }

            string normalized = displayName.ToLowerInvariant();
            if (normalized.Contains("wi-fi") || normalized.Contains("wifi") || normalized.Contains("router"))
            {
                return DeviceType.Router;
            }
            if (normalized.Contains("pc"))
            {
                return DeviceType.PC;
            }
            if (normalized.Contains("onu"))
            {
                return DeviceType.ONU;
            }
            if (normalized == "sc" || normalized.Contains("光コンセント"))
            {
                return DeviceType.SC;
            }

            return DeviceType.None;
        }

        private void AppendConnectionLine(StringBuilder sb, string sourceAlias, string targetAlias, string label = null)
        {
            if (string.IsNullOrEmpty(label))
            {
                sb.AppendLine($"{sourceAlias} -- {targetAlias}");
                return;
            }

            sb.AppendLine($"{sourceAlias} -- {targetAlias} : {label}");
        }

        private string FormatConnectionLabel(CableType cableType)
        {
            switch (cableType)
            {
                case CableType.LAN:
                    return "LAN";
                case CableType.Optical:
                    return "Optical";
                default:
                    return cableType.ToString();
            }
        }

        private string FormatCurrentConnectionLabel(NetworkExerciseManager.CurrentConnection conn)
        {
            string portA = FormatPortLabel(conn.portA);
            string portB = FormatPortLabel(conn.portB);
            string cable = FormatConnectionLabel(conn.cableType);

            if (string.IsNullOrEmpty(portA) || string.IsNullOrEmpty(portB))
            {
                return cable;
            }

            return $"{portA} - {portB} / {cable}";
        }

        private string FormatTargetConnectionLabel(NetworkExerciseManager.TargetConnection conn)
        {
            string portA = FormatPortTypeLabel(conn.port1);
            string portB = FormatPortTypeLabel(conn.port2);
            string cable = FormatConnectionLabel(conn.cableType);

            if (string.IsNullOrEmpty(portA) || string.IsNullOrEmpty(portB))
            {
                return cable;
            }

            return $"{portA} - {portB} / {cable}";
        }

        private string FormatPortLabel(NetworkPortIdentity port)
        {
            if (port == null)
            {
                return string.Empty;
            }

            return FormatPortTypeLabel(port.portType);
        }

        private string FormatPortTypeLabel(PortType portType)
        {
            switch (portType)
            {
                case PortType.OpticalFiber:
                    return "Optical";
                case PortType.UNI:
                    return "UNI";
                case PortType.WAN:
                    return "WAN";
                case PortType.LAN1:
                    return "LAN1";
                case PortType.LAN2:
                    return "LAN2";
                case PortType.LAN3:
                    return "LAN3";
                default:
                    return string.Empty;
            }
        }

        private void AddIfMissing(List<string> items, string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return;
            }

            if (!items.Contains(value))
            {
                items.Add(value);
            }
        }

        private string MakeSafeAlias(string text)
        {
            return text.Replace(" ", "_").Replace("-", "_").Replace(".", "_");
        }
    }
}
