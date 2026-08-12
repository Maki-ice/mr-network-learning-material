using UnityEngine;
using UnityEditor;
using System.Text;
using System.IO;
using TryAR.Snap;

/// <summary>
/// ONU-Router接続問題を診断するためのエディタスクリプト
/// Tools > TryAR > Connection Diagnostic で実行
/// </summary>
public class ConnectionDiagnostic : MonoBehaviour
{
    [MenuItem("Tools/TryAR/Connection Diagnostic")]
    public static void Execute()
    {
        var sb = new StringBuilder();
        sb.AppendLine("=== 接続認識 診断レポート ===");
        sb.AppendLine($"Time: {System.DateTime.Now}");
        sb.AppendLine();

        // 1. NetworkExerciseManagerを探す
        sb.AppendLine("=== 1. NetworkExerciseManager ===" );
        var exerciseManager = Object.FindFirstObjectByType<NetworkExerciseManager>();
        if (exerciseManager == null)
        {
            sb.AppendLine("  ERROR: NetworkExerciseManager が見つかりません！");
            OutputReport(sb);
            return;
        }
        sb.AppendLine($"  Found: {exerciseManager.gameObject.name}");
        sb.AppendLine($"  allDevices.Count: {exerciseManager.allDevices?.Count ?? -1}");
        sb.AppendLine();

        // 2. 全デバイスとそのポートを詳細にリストアップ
        sb.AppendLine("=== 2. 登録デバイスとポート詳細 ===");
        if (exerciseManager.allDevices != null)
        {
            foreach (var device in exerciseManager.allDevices)
            {
                if (device == null)
                {
                    sb.AppendLine("  - [NULL] デバイス参照がnullです！");
                    continue;
                }

                sb.AppendLine();
                sb.AppendLine($"  デバイス: {device.deviceName} ({device.deviceType})");
                sb.AppendLine($"    GameObject: {device.gameObject.name}");
                sb.AppendLine($"    Active: {device.gameObject.activeInHierarchy}");
                sb.AppendLine($"    ports.Count: {device.ports?.Count ?? -1}");

                if (device.ports != null)
                {
                    foreach (var port in device.ports)
                    {
                        if (port == null)
                        {
                            sb.AppendLine($"      - [NULL] ポート参照がnullです！");
                            continue;
                        }

                        sb.AppendLine();
                        sb.AppendLine($"      ポート: {port.portType}");
                        sb.AppendLine($"        GameObject: {port.gameObject.name}");
                        sb.AppendLine($"        Active: {port.gameObject.activeInHierarchy}");
                        sb.AppendLine($"        parentDevice: {(port.parentDevice != null ? port.parentDevice.deviceName : "NULL")}");
                        sb.AppendLine($"        linkedSnapZone: {(port.linkedSnapZone != null ? "OK" : "NULL (問題!)")}");

                        // linkedSnapZoneがnullの場合、SimpleSnapZoneコンポーネントを探す
                        if (port.linkedSnapZone == null)
                        {
                            var snapZone = port.GetComponent<SimpleSnapZone>();
                            if (snapZone != null)
                            {
                                sb.AppendLine($"          -> SimpleSnapZone はあるがlinkedSnapZoneが未設定 (Start()が呼ばれていない可能性)");
                            }
                            else
                            {
                                sb.AppendLine($"          -> SimpleSnapZoneコンポーネントが存在しません！");
                            }
                        }
                        else
                        {
                            sb.AppendLine($"        CurrentGrabbable: {(port.linkedSnapZone.CurrentGrabbable != null ? port.linkedSnapZone.CurrentGrabbable.gameObject.name : "NULL (未接続)")}");
                            
                            if (port.linkedSnapZone.CurrentGrabbable != null)
                            {
                                var connector = port.linkedSnapZone.CurrentGrabbable.GetComponent<CableConnectorIdentity>();
                                if (connector != null)
                                {
                                    sb.AppendLine($"        CableConnector: {connector.parentCable?.cableId} ({connector.parentCable?.cableType})");
                                }
                                else
                                {
                                    sb.AppendLine($"        CableConnector: NULL (問題!)");
                                }
                            }
                        }
                    }
                }
            }
        }
        else
        {
            sb.AppendLine("  ERROR: allDevices リストがnullです！");
        }

        // 3. ONU と Router のチェック
        sb.AppendLine();
        sb.AppendLine("=== 3. ONU-Router 接続チェック ===");
        
        NetworkDeviceIdentity onuDevice = null;
        NetworkDeviceIdentity routerDevice = null;
        
        if (exerciseManager.allDevices != null)
        {
            foreach (var device in exerciseManager.allDevices)
            {
                if (device == null) continue;
                if (device.deviceType == DeviceType.ONU) onuDevice = device;
                if (device.deviceType == DeviceType.Router) routerDevice = device;
            }
        }

        sb.AppendLine($"  ONU デバイス: {(onuDevice != null ? onuDevice.deviceName : "見つかりません！")}");
        sb.AppendLine($"  Router デバイス: {(routerDevice != null ? routerDevice.deviceName : "見つかりません！")}");

        if (onuDevice != null)
        {
            var uniPort = onuDevice.ports?.Find(p => p != null && p.portType == PortType.UNI);
            sb.AppendLine($"  ONU UNIポート: {(uniPort != null ? "あり" : "見つかりません！")}");
            if (uniPort != null)
            {
                sb.AppendLine($"    linkedSnapZone: {(uniPort.linkedSnapZone != null ? "OK" : "NULL")}");
            }
        }

        if (routerDevice != null)
        {
            var wanPort = routerDevice.ports?.Find(p => p != null && p.portType == PortType.WAN);
            sb.AppendLine($"  Router WANポート: {(wanPort != null ? "あり" : "見つかりません！")}");
            if (wanPort != null)
            {
                sb.AppendLine($"    linkedSnapZone: {(wanPort.linkedSnapZone != null ? "OK" : "NULL")}");
            }
        }

        // 4. AnswerKeyのチェック
        sb.AppendLine();
        sb.AppendLine("=== 4. AnswerKey ===" );
        if (exerciseManager.answerKey != null)
        {
            sb.AppendLine($"  answerKey.Count: {exerciseManager.answerKey.Count}");
            foreach (var ak in exerciseManager.answerKey)
            {
                sb.AppendLine($"    {ak.device1}.{ak.port1} <--{ak.cableType}--> {ak.device2}.{ak.port2}");
            }
        }
        else
        {
            sb.AppendLine("  answerKey: NULL");
        }

        // 5. 現在の接続状態をスキャン
        sb.AppendLine();
        sb.AppendLine("=== 5. 現在の検出接続状態 ===");
        var currentConnections = exerciseManager.GetCurrentConnections();
        sb.AppendLine($"  検出された接続数: {currentConnections?.Count ?? 0}");
        if (currentConnections != null)
        {
            foreach (var conn in currentConnections)
            {
                sb.AppendLine($"    {conn.portA?.parentDeviceName}.{conn.portA?.portType} <--{conn.cableType}--> {conn.portB?.parentDeviceName}.{conn.portB?.portType}");
            }
        }

        var partialConnections = exerciseManager.GetPartialConnections();
        sb.AppendLine($"  部分接続数（片方のみ）: {partialConnections?.Count ?? 0}");
        if (partialConnections != null)
        {
            foreach (var partial in partialConnections)
            {
                sb.AppendLine($"    {partial.connectedPort?.parentDeviceName}.{partial.connectedPort?.portType} ({partial.cableType}) - 反対側未接続");
            }
        }

        OutputReport(sb);
    }

    private static void OutputReport(StringBuilder sb)
    {
        string path = Path.Combine(Application.dataPath, "ConnectionDiagnostic.txt");
        File.WriteAllText(path, sb.ToString());
        Debug.Log($"診断レポートを保存しました: {path}");
        Debug.Log(sb.ToString());
        EditorUtility.RevealInFinder(path);
    }
}
