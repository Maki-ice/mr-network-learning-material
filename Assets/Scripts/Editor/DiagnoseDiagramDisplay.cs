using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TryAR.PlantUML;
using System.Text;
using System.IO;

/// <summary>
/// DiagramDisplayの設定状況を詳細にダンプするスクリプト
/// </summary>
public class DiagnoseDiagramDisplay : MonoBehaviour
{
    [MenuItem("Tools/TryAR/Diagnose Diagram Display Configuration")]
    public static void Execute()
    {
        var sb = new StringBuilder();
        sb.AppendLine("=== DIAGRAM DISPLAY CONFIGURATION DIAGNOSIS ===");
        sb.AppendLine($"Time: {System.DateTime.Now}");
        sb.AppendLine();

        // ConnectionPanelを探す
        GameObject connPanel = GameObject.Find("ConnectionPanel");
        if (connPanel == null)
        {
            GameObject exercisePanel = GameObject.Find("ExercisePanel");
            if (exercisePanel != null)
            {
                connPanel = FindChildRecursive(exercisePanel.transform, "ConnectionPanel")?.gameObject;
            }
        }

        if (connPanel == null)
        {
            sb.AppendLine("ERROR: ConnectionPanel not found!");
            SaveLog(sb);
            return;
        }

        sb.AppendLine($"ConnectionPanel found: {GetPath(connPanel)}");
        sb.AppendLine($"  Active: {connPanel.activeInHierarchy}");
        sb.AppendLine();

        // ConnectionPanel配下のManualConnectionDiagramを探す
        var diagrams = connPanel.GetComponentsInChildren<ManualConnectionDiagram>(true);
        sb.AppendLine($"ManualConnectionDiagram components found: {diagrams.Length}");
        
        foreach (var diagram in diagrams)
        {
            sb.AppendLine();
            sb.AppendLine($"--- {GetPath(diagram.gameObject)} ---");
            sb.AppendLine($"  GameObject Active: {diagram.gameObject.activeInHierarchy}");
            
            // SerializedObjectでフィールド値を読み取る
            SerializedObject so = new SerializedObject(diagram);
            
            var targetDisplayProp = so.FindProperty("_targetDisplay");
            sb.AppendLine($"  _targetDisplay: {(targetDisplayProp?.objectReferenceValue != null ? targetDisplayProp.objectReferenceValue.name : "NULL ← FIX NEEDED!")}");
            
            var autoRefreshProp = so.FindProperty("_autoRefreshOnConnectionChange");
            sb.AppendLine($"  _autoRefreshOnConnectionChange: {autoRefreshProp?.boolValue}");
            
            var refreshOnStartProp = so.FindProperty("_refreshOnStart");
            sb.AppendLine($"  _refreshOnStart: {refreshOnStartProp?.boolValue}");
            
            var maxWidthProp = so.FindProperty("_maxImageWidth");
            sb.AppendLine($"  _maxImageWidth: {maxWidthProp?.intValue}");
            
            var maxHeightProp = so.FindProperty("_maxImageHeight");
            sb.AppendLine($"  _maxImageHeight: {maxHeightProp?.intValue}");
            
            // RawImageを確認
            RawImage rawImage = diagram.GetComponent<RawImage>();
            sb.AppendLine($"  RawImage on same object: {(rawImage != null ? "YES" : "NO ← FIX NEEDED!")}");
            if (rawImage != null)
            {
                sb.AppendLine($"    texture: {(rawImage.texture != null ? rawImage.texture.name : "NULL (normal before rendering)")}");
            }
        }

        // 依存関係を確認
        sb.AppendLine();
        sb.AppendLine("=== DEPENDENCIES CHECK ===");
        
        var exerciseManager = Object.FindFirstObjectByType<NetworkExerciseManager>();
        sb.AppendLine($"NetworkExerciseManager: {(exerciseManager != null ? "FOUND on " + exerciseManager.gameObject.name : "NOT FOUND!")}");
        
        var diagramExporter = Object.FindFirstObjectByType<NetworkDiagramExporter>();
        sb.AppendLine($"NetworkDiagramExporter: {(diagramExporter != null ? "FOUND on " + diagramExporter.gameObject.name : "NOT FOUND!")}");
        
        // トリガーとなるボタンを確認
        sb.AppendLine();
        sb.AppendLine("=== TRIGGER BUTTON CHECK ===");
        
        // 正誤判定ボタンを確認
        GameObject checkButton = FindChildRecursive(connPanel.transform, "CheckButton")?.gameObject;
        if (checkButton == null) checkButton = GameObject.Find("CheckButton");
        
        if (checkButton != null)
        {
            var btn = checkButton.GetComponent<Button>();
            sb.AppendLine($"CheckButton found: {GetPath(checkButton)}");
            sb.AppendLine($"  Persistent Listeners: {btn?.onClick.GetPersistentEventCount()}");
        }
        else
        {
            sb.AppendLine("CheckButton: NOT FOUND");
        }

        SaveLog(sb);
    }

    private static void SaveLog(StringBuilder sb)
    {
        string path = Path.Combine(Application.dataPath, "DiagramConfigDiagnosis.txt");
        File.WriteAllText(path, sb.ToString());
        Debug.Log($"Diagnosis saved to {path}");
        Debug.Log(sb.ToString());
    }

    private static Transform FindChildRecursive(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name == name) return child;
            Transform found = FindChildRecursive(child, name);
            if (found != null) return found;
        }
        return null;
    }

    private static string GetPath(GameObject go)
    {
        string path = "/" + go.name;
        Transform t = go.transform.parent;
        while (t != null)
        {
            path = "/" + t.name + path;
            t = t.parent;
        }
        return path;
    }
}
