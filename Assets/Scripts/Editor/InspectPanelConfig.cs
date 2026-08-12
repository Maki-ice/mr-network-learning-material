using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEditor;

public class InspectPanelConfig : MonoBehaviour
{
    [MenuItem("Tools/TryAR/Inspect Panel Config")]
    public static void Inspect()
    {
        var problemPanel = GameObject.Find("ProblemPanel");
        // Try finding AIPanel by name, or fallback to HintFeedbackPanel as used in setup script
        var aiPanel = GameObject.Find("AIPanel");
        if (aiPanel == null) aiPanel = GameObject.Find("HintFeedbackPanel");

        Debug.Log("--- Inspection Start ---");

        InspectPanel("ProblemPanel", problemPanel);
        InspectPanel("AIPanel", aiPanel);

        Debug.Log("--- UI Hierarchy Check ---");
        if (aiPanel != null)
        {
            Transform parent = aiPanel.transform.parent;
            while (parent != null)
            {
                Debug.Log($"Parent of AIPanel: {parent.name} (Active: {parent.gameObject.activeInHierarchy})");
                var canvas = parent.GetComponent<Canvas>();
                if (canvas != null) Debug.Log($"  -> Has Canvas (RenderMode: {canvas.renderMode}, SortingOrder: {canvas.sortingOrder})");
                var raycaster = parent.GetComponent<GraphicRaycaster>();
                if (raycaster != null) Debug.Log("  -> Has GraphicRaycaster");
                parent = parent.parent;
            }
        }
    }

    private static void InspectPanel(string label, GameObject panel)
    {
        if (panel == null)
        {
            Debug.LogError($"[{label}] NOT FOUND in scene.");
            return;
        }

        Debug.Log($"[{label}] Found: {panel.name} (Active: {panel.activeInHierarchy}, Layer: {LayerMask.LayerToName(panel.layer)})");
        
        var rect = panel.GetComponent<RectTransform>();
        Debug.Log($"  Rect: {rect.rect}, Pos: {rect.position}, Scale: {rect.localScale}");

        var graphics = panel.GetComponentsInChildren<Graphic>();
        Debug.Log($"  Graphics count: {graphics.Length}");
        foreach (var g in graphics)
        {
            Debug.Log($"    - {g.name} ({g.GetType().Name}): RaycastTarget={g.raycastTarget}, Depth={g.depth}");
        }

        var buttons = panel.GetComponentsInChildren<Button>();
        Debug.Log($"  Buttons count: {buttons.Length}");
        foreach (var b in buttons)
        {
            Debug.Log($"    - {b.name}: Interactable={b.interactable}");
            var image = b.targetGraphic as Image;
            if (image != null)
                Debug.Log($"      -> TargetGraphic RaycastTarget={image.raycastTarget}");
        }
        
        var canvas = panel.GetComponent<Canvas>();
        if (canvas != null) Debug.Log("  -> Has Canvas component on itself");
        var raycaster = panel.GetComponent<GraphicRaycaster>();
        if (raycaster != null) Debug.Log("  -> Has GraphicRaycaster component on itself");
    }
}
