using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TryAR.PlantUML;

/// <summary>
/// ConnectionPanel配下のDiagramDisplayにManualConnectionDiagramを追加し、設定を行うスクリプト
/// </summary>
public static class SetupDiagramDisplay
{
    [MenuItem("Tools/TryAR/Setup Diagram Display in ConnectionPanel")]
    public static void Execute()
    {
        // ConnectionPanelを探す
        GameObject connPanel = GameObject.Find("ConnectionPanel");
        if (connPanel == null)
        {
            // ExercisePanel配下から探す
            GameObject exercisePanel = GameObject.Find("ExercisePanel");
            if (exercisePanel != null)
            {
                connPanel = FindChildRecursive(exercisePanel.transform, "ConnectionPanel")?.gameObject;
            }
        }

        if (connPanel == null)
        {
            Debug.LogError("ConnectionPanel not found!");
            return;
        }

        Debug.Log($"Found ConnectionPanel: {GetPath(connPanel)}");

        // ConnectionPanel配下のDiagramDisplayを探す
        Transform diagramDisplayT = FindChildRecursive(connPanel.transform, "DiagramDisplay");
        
        if (diagramDisplayT == null)
        {
            // RawImageを持つ子を探してDiagramDisplayとして使用
            RawImage[] rawImages = connPanel.GetComponentsInChildren<RawImage>(true);
            foreach (var ri in rawImages)
            {
                if (ri.transform.parent == connPanel.transform || ri.transform.IsChildOf(connPanel.transform))
                {
                    diagramDisplayT = ri.transform;
                    Debug.Log($"Using RawImage as DiagramDisplay: {GetPath(ri.gameObject)}");
                    break;
                }
            }
        }

        if (diagramDisplayT == null)
        {
            Debug.LogError("DiagramDisplay or RawImage not found under ConnectionPanel!");
            return;
        }

        GameObject diagramDisplay = diagramDisplayT.gameObject;
        Debug.Log($"Found DiagramDisplay: {GetPath(diagramDisplay)}");

        // RawImageを取得
        RawImage rawImage = diagramDisplay.GetComponent<RawImage>();
        if (rawImage == null)
        {
            Debug.LogError("DiagramDisplay doesn't have RawImage component!");
            return;
        }

        // ManualConnectionDiagramを追加（既にあればスキップ）
        ManualConnectionDiagram mcd = diagramDisplay.GetComponent<ManualConnectionDiagram>();
        if (mcd == null)
        {
            Undo.RecordObject(diagramDisplay, "Add ManualConnectionDiagram");
            mcd = diagramDisplay.AddComponent<ManualConnectionDiagram>();
            Debug.Log("ManualConnectionDiagram component added.");
        }
        else
        {
            Debug.Log("ManualConnectionDiagram already exists.");
        }

        // SerializedObjectで設定を行う
        SerializedObject so = new SerializedObject(mcd);
        
        // TargetDisplayを設定
        var targetDisplayProp = so.FindProperty("_targetDisplay");
        if (targetDisplayProp != null)
        {
            targetDisplayProp.objectReferenceValue = rawImage;
        }

        so.ApplyModifiedProperties();

        // RectTransformをストレッチ設定に
        RectTransform rt = diagramDisplay.GetComponent<RectTransform>();
        if (rt != null)
        {
            Undo.RecordObject(rt, "Adjust DiagramDisplay to Stretch");
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Debug.Log("RectTransform set to stretch to parent");
        }

        EditorUtility.SetDirty(diagramDisplay);
        Debug.Log("DiagramDisplay setup complete! Please save the scene.");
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
