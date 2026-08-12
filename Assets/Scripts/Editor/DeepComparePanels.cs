using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using System.Text;
using System.IO;
using System;

public class DeepComparePanels : MonoBehaviour
{
    [MenuItem("Tools/TryAR/Deep Compare Panels")]
    public static void Execute()
    {
        var sb = new StringBuilder();
        Log(sb, "=== ULTIMATE DEEP COMPARISON REPORT ===");
        Log(sb, $"Time: {DateTime.Now}");

        // Find panels by trying various methods
        GameObject problemPanel = FindPanel("ProblemPanel");
        GameObject aiPanel = FindPanel("AIHintPanel");
        if (aiPanel == null) aiPanel = FindPanel("HintFeedbackPanel");
        GameObject connectionPanel = FindPanel("ConnectionPanel");

        if (problemPanel == null) Log(sb, "CRITICAL: ProblemPanel not found.");
        if (aiPanel == null) Log(sb, "CRITICAL: AIHintPanel not found.");
        if (connectionPanel == null) Log(sb, "CRITICAL: ConnectionPanel not found.");

        if (problemPanel != null) InspectGameObject(sb, "ProblemPanel (WORKING)", problemPanel);
        if (aiPanel != null) InspectGameObject(sb, "AIHintPanel (BROKEN)", aiPanel);
        if (connectionPanel != null) InspectGameObject(sb, "ConnectionPanel (BROKEN?)", connectionPanel);

        // Dump FeedBackPanel specifically
        GameObject fbPanel = FindPanel("FeedBackPanel");
        if (fbPanel != null) InspectGameObject(sb, "FeedBackPanel (TARGET)", fbPanel);

        // Inspect Parent (CanvasRoot)
        if (problemPanel != null && problemPanel.transform.parent != null)
        {
            InspectGameObject(sb, "SHARED PARENT (CanvasRoot)", problemPanel.transform.parent.gameObject);
        }

        // Compare Buttons specifically
        GameObject workingButton = FindChildRecursive(problemPanel, "FinishButton");
        GameObject targetButton = FindChildRecursive(aiPanel, "AIHintButton");

        if (workingButton != null) InspectGameObject(sb, "WORKING BUTTON (FinishButton)", workingButton);
        if (targetButton != null) InspectGameObject(sb, "TARGET BUTTON (AIHintButton)", targetButton);

        // Check for ISDK Poke Interaction
        if (problemPanel != null && problemPanel.transform.parent != null)
        {
            GameObject poke = FindChildRecursive(problemPanel.transform.parent.gameObject, "ISDK_PokeInteraction");
            if (poke != null) InspectGameObject(sb, "INTERACTION COMPONENT (Poke)", poke);
        }

        // Save to file
        string path = Path.Combine(Application.dataPath, "PanelComparisonLog.txt");
        File.WriteAllText(path, sb.ToString());
        Debug.Log($"Comparison report saved to: {path}");
        EditorUtility.DisplayDialog("Comparison Complete", $"Report saved to Assets/PanelComparisonLog.txt.", "OK");
    }

    [MenuItem("Tools/TryAR/Dump Entire Hierarchy")]
    public static void DumpHierarchy()
    {
        var sb = new StringBuilder();
        Log(sb, $"=== SCENE HIERARCHY DUMP ===");
        Log(sb, $"Time: {DateTime.Now}");

        foreach (GameObject root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
        {
            DumpRecursive(sb, root.transform, 0);
        }

        string path = Path.Combine(Application.dataPath, "SceneHierarchyDump.txt");
        File.WriteAllText(path, sb.ToString());
        Debug.Log($"Hierarchy dump saved to: {path}");
        EditorUtility.DisplayDialog("Dump Complete", $"Hierarchy saved to Assets/SceneHierarchyDump.txt.", "OK");
    }

    private static void Log(StringBuilder sb, string msg)
    {
        sb.AppendLine(msg);
        Debug.Log(msg);
    }

    private static void DumpRecursive(StringBuilder sb, Transform t, int depth)
    {
        string indent = new string(' ', depth * 2);
        sb.AppendLine($"{indent}{t.name} (ActiveInHierarchy: {t.gameObject.activeInHierarchy}, Layer: {LayerMask.LayerToName(t.gameObject.layer)})");
        foreach (Transform child in t)
        {
            DumpRecursive(sb, child, depth + 1);
        }
    }

    private static GameObject FindPanel(string name)
    {
        // Method 1: GameObject.Find
        GameObject go = GameObject.Find(name);
        if (go != null) return go;

        // Method 2: Search in all roots
        foreach (GameObject root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (root.name == name) return root;
            Transform t = FindRecursive(root.transform, name);
            if (t != null) return t.gameObject;
        }
        return null;
    }

    private static Transform FindRecursive(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name == name) return child;
            Transform found = FindRecursive(child, name);
            if (found != null) return found;
        }
        return null;
    }

    private static GameObject FindChildRecursive(GameObject parent, string name)
    {
        if (parent == null) return null;
        Transform t = FindRecursive(parent.transform, name);
        return t != null ? t.gameObject : null;
    }

    private static void InspectGameObject(StringBuilder sb, string label, GameObject go)
    {
        Log(sb, $"\n--- INSPECTING {label}: {go.name} ---");
        Log(sb, $" Path: {GetGameObjectPath(go)}");
        Log(sb, $" Layer: {go.layer} ({LayerMask.LayerToName(go.layer)})");
        Log(sb, $" Active: {go.activeInHierarchy} (Self: {go.activeSelf})");
        
        var rt = go.GetComponent<RectTransform>();
        if (rt)
        {
            Log(sb, $" Pos: {rt.position}, LocalPos: {rt.localPosition}, Scale: {rt.localScale}");
            Log(sb, $" SizeDelta: {rt.sizeDelta}, Anchors: {rt.anchorMin} to {rt.anchorMax}, Pivot: {rt.pivot}");
        }

        Log(sb, " [Components]");
        foreach (var c in go.GetComponents<Component>())
        {
            if (c == null) { Log(sb, "  - Missing Script!"); continue; }
            string status = "";
            if (c is Behaviour b) status = b.enabled ? "[Enabled]" : "[DISABLED]";
            Log(sb, $"  - {c.GetType().FullName} {status}");

            if (c is Canvas canv)
                Log(sb, $"    Mode: {canv.renderMode}, Camera: {(canv.worldCamera != null ? canv.worldCamera.name : "NULL")}, Order: {canv.sortingOrder}");
            if (c is GraphicRaycaster gr)
                Log(sb, $"    IgnoreReversed: {gr.ignoreReversedGraphics}, Blocking: {gr.blockingObjects}");
            if (c is CanvasGroup cg)
                Log(sb, $"    Alpha: {cg.alpha}, Interactable: {cg.interactable}, BlocksRaycasts: {cg.blocksRaycasts}");
        }

        Log(sb, " [Direct Children]");
        foreach (Transform child in go.transform)
        {
            Log(sb, $"  > {child.name} (ActiveSelf: {child.gameObject.activeSelf}, Layer: {LayerMask.LayerToName(child.gameObject.layer)})");
            var btn = child.GetComponent<Button>();
            if (btn)
            {
                Log(sb, $"    BUTTON FOUND: Interactable={btn.interactable}");
                var img = child.GetComponent<Image>();
                if (img) Log(sb, $"    IMAGE: raycastTarget={img.raycastTarget}");
            }
        }
    }

    private static string GetGameObjectPath(GameObject obj)
    {
        string path = "/" + obj.name;
        while (obj.transform.parent != null)
        {
            obj = obj.transform.parent.gameObject;
            path = "/" + obj.name + path;
        }
        return path;
    }
}
