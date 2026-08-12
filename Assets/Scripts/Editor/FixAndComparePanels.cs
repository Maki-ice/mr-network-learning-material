using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using System;
using System.Reflection;

public class FixAndComparePanels : MonoBehaviour
{
    [MenuItem("Tools/TryAR/Fix And Compare Panels")]
    public static void Execute()
    {
        var problemPanel = GameObject.Find("ProblemPanel");
        // AIPanel or HintFeedbackPanel
        var aiPanel = GameObject.Find("AIPanel");
        if (aiPanel == null) aiPanel = GameObject.Find("HintFeedbackPanel");

        if (problemPanel == null)
        {
            Debug.LogError("ProblemPanel not found! Cannot compare.");
            return;
        }
        if (aiPanel == null)
        {
            Debug.LogError("AIPanel (or HintFeedbackPanel) not found!");
            return;
        }

        Debug.Log($"Comparing {problemPanel.name} (Source) -> {aiPanel.name} (Target)");

        Undo.RecordObject(aiPanel, "Fix AIPanel Components");

        // 1. Copy Canvas
        var srcCanvas = problemPanel.GetComponent<Canvas>();
        var dstCanvas = aiPanel.GetComponent<Canvas>();
        if (srcCanvas != null)
        {
            if (dstCanvas == null) 
            {
                dstCanvas = Undo.AddComponent<Canvas>(aiPanel);
                Debug.Log("Added missing Canvas to AIPanel");
            }
            
            // Apply essential settings
            if (dstCanvas.renderMode != srcCanvas.renderMode)
            {
                dstCanvas.renderMode = srcCanvas.renderMode;
                Debug.Log($"Updated RenderMode to {srcCanvas.renderMode}");
            }
            if (dstCanvas.worldCamera != srcCanvas.worldCamera)
            {
                dstCanvas.worldCamera = srcCanvas.worldCamera;
                 Debug.Log($"Updated WorldCamera");
            }
            
            // Copy sorting info
            dstCanvas.sortingLayerID = srcCanvas.sortingLayerID;
            dstCanvas.sortingOrder = srcCanvas.sortingOrder;
            dstCanvas.additionalShaderChannels = srcCanvas.additionalShaderChannels;
        }

        // 2. Copy GraphicRaycaster
        var srcRaycaster = problemPanel.GetComponent<GraphicRaycaster>();
        var dstRaycaster = aiPanel.GetComponent<GraphicRaycaster>();
        if (srcRaycaster != null)
        {
            if (dstRaycaster == null) 
            {
                dstRaycaster = Undo.AddComponent<GraphicRaycaster>(aiPanel);
                Debug.Log("Added missing GraphicRaycaster to AIPanel");
            }
            
            // Copy generic properties if needed, but defaults are usually fine
            dstRaycaster.blockingObjects = srcRaycaster.blockingObjects;
            dstRaycaster.ignoreReversedGraphics = srcRaycaster.ignoreReversedGraphics;
        }

        // 3. Copy Oculus Interaction Components (or any other missing components)
        // We filter by namespace starting with "Oculus.Interaction"
        foreach(var comp in problemPanel.GetComponents<Component>())
        {
            if (comp == null) continue;
            
            Type type = comp.GetType();
            // Skip standard Unity components we already handled or want to ignore
            if (type == typeof(Transform) || type == typeof(RectTransform) || 
                type == typeof(Canvas) || type == typeof(GraphicRaycaster) || 
                type == typeof(CanvasScaler) || type == typeof(VerticalLayoutGroup) ||
                type == typeof(ContentSizeFitter)) 
            {
                continue;
            }

            // Check if it's an interaction component
            bool isInteraction = (type.Namespace != null && type.Namespace.Contains("Interaction"));
            
            // Or just any missing component that seems relevant? 
            // Let's be aggressive and add missing Oculus components.
            if (isInteraction)
            {
                if (aiPanel.GetComponent(type) == null)
                {
                    Undo.AddComponent(aiPanel.gameObject, type);
                    Debug.Log($"Added missing component: {type.Name}");
                    
                    // Try to copy fields? (Simple copy)
                    // EditorUtility.CopySerialized(comp, aiPanel.GetComponent(type)); 
                    // CopySerialized replaces the whole object, might be safer to let it init default
                }
            }
        }
        
        Debug.Log("Fix Complete. Please verify in Play Mode.");
        EditorUtility.DisplayDialog("Fix Complete", "Applied Canvas/Raycaster settings and missing Interaction components from ProblemPanel to AIPanel.", "OK");
    }
}
