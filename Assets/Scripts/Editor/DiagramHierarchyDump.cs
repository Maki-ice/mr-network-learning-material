using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using System.Text;
using System.IO;
using TryAR.PlantUML;

public class DiagramHierarchyDump : MonoBehaviour
{
    [MenuItem("Tools/TryAR/Dump Diagram Hierarchy")]
    public static void Execute()
    {
        var sb = new StringBuilder();
        sb.AppendLine("=== DIAGRAM HIERARCHY DUMP ===");
        sb.AppendLine($"Time: {System.DateTime.Now}");
        sb.AppendLine();

        // ManualConnectionDiagramを検索
        var manualDiagrams = Resources.FindObjectsOfTypeAll<ManualConnectionDiagram>();
        sb.AppendLine($"--- ManualConnectionDiagram instances: {manualDiagrams.Length} ---");
        foreach (var md in manualDiagrams)
        {
            if (md.hideFlags != HideFlags.None || md.gameObject.scene.name == null) continue;
            DumpDiagramComponent(sb, md);
        }

        // PlantUMLRendererを検索
        var renderers = Resources.FindObjectsOfTypeAll<PlantUMLRenderer>();
        sb.AppendLine($"\n--- PlantUMLRenderer instances: {renderers.Length} ---");
        foreach (var r in renderers)
        {
            if (r.hideFlags != HideFlags.None || r.gameObject.scene.name == null) continue;
            DumpRendererComponent(sb, r);
        }

        // DiagramDisplayという名前のオブジェクトを検索
        sb.AppendLine("\n--- Objects named 'DiagramDisplay' ---");
        foreach (GameObject root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
        {
            FindByName(root.transform, "DiagramDisplay", sb);
        }

        // ConnectionPanelを検索
        sb.AppendLine("\n--- ConnectionPanel hierarchy ---");
        GameObject connPanel = GameObject.Find("ConnectionPanel");
        if (connPanel != null)
        {
            DumpHierarchy(sb, connPanel.transform, 0);
        }
        else
        {
            sb.AppendLine("ConnectionPanel not found");
        }

        string path = Path.Combine(Application.dataPath, "DiagramHierarchyDump.txt");
        File.WriteAllText(path, sb.ToString());
        Debug.Log($"Diagram hierarchy dumped to {path}");
    }

    private static void DumpDiagramComponent(StringBuilder sb, ManualConnectionDiagram md)
    {
        sb.AppendLine($"\n  GameObject: {GetPath(md.gameObject)}");
        sb.AppendLine($"    Active: {md.gameObject.activeInHierarchy}");
        sb.AppendLine($"    TargetDisplay: {(md.TargetDisplay != null ? md.TargetDisplay.name : "NULL")}");
        
        // SerializedObjectでプライベートフィールドを読み取る
        SerializedObject so = new SerializedObject(md);
        sb.AppendLine($"    _autoRefreshOnConnectionChange: {so.FindProperty("_autoRefreshOnConnectionChange")?.boolValue}");
        sb.AppendLine($"    _refreshOnStart: {so.FindProperty("_refreshOnStart")?.boolValue}");
        sb.AppendLine($"    _maxImageWidth: {so.FindProperty("_maxImageWidth")?.intValue}");
        sb.AppendLine($"    _maxImageHeight: {so.FindProperty("_maxImageHeight")?.intValue}");
    }

    private static void DumpRendererComponent(StringBuilder sb, PlantUMLRenderer r)
    {
        sb.AppendLine($"\n  GameObject: {GetPath(r.gameObject)}");
        sb.AppendLine($"    Active: {r.gameObject.activeInHierarchy}");
        sb.AppendLine($"    targetDisplay: {(r.targetDisplay != null ? r.targetDisplay.name : "NULL")}");
        sb.AppendLine($"    targetContainer: {(r.targetContainer != null ? r.targetContainer.name : "NULL")}");
    }

    private static void FindByName(Transform parent, string name, StringBuilder sb)
    {
        if (parent.name == name)
        {
            sb.AppendLine($"\n  Found: {GetPath(parent.gameObject)}");
            var rawImage = parent.GetComponent<RawImage>();
            if (rawImage != null)
            {
                sb.AppendLine($"    RawImage: present, texture={rawImage.texture?.name ?? "NULL"}");
            }
            var rt = parent.GetComponent<RectTransform>();
            if (rt != null)
            {
                sb.AppendLine($"    RectTransform: size={rt.rect.width}x{rt.rect.height}, sizeDelta={rt.sizeDelta}");
            }
            // 親オブジェクトも確認
            if (parent.parent != null)
            {
                sb.AppendLine($"    Parent: {parent.parent.name}");
            }
        }
        foreach (Transform child in parent)
        {
            FindByName(child, name, sb);
        }
    }

    private static void DumpHierarchy(StringBuilder sb, Transform t, int depth)
    {
        string indent = new string(' ', depth * 2);
        sb.AppendLine($"{indent}{t.name} (Active: {t.gameObject.activeInHierarchy})");
        
        var rawImage = t.GetComponent<RawImage>();
        if (rawImage != null) sb.AppendLine($"{indent}  [RawImage]");
        
        var md = t.GetComponent<ManualConnectionDiagram>();
        if (md != null) sb.AppendLine($"{indent}  [ManualConnectionDiagram]");
        
        foreach (Transform child in t)
        {
            DumpHierarchy(sb, child, depth + 1);
        }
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
