using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;

/// <summary>
/// パネルレイアウトを最適化：ボタンを下部に配置し、コンテンツがはみ出さないようにする
/// </summary>
public class PanelLayoutOptimizer : EditorWindow
{
    [MenuItem("Tools/Optimize Panel Layout")]
    public static void OptimizePanelLayout()
    {
        // AIPanel を最適化（ボタンを下部に）
        OptimizeAIPanel();
        
        // PlrblemPanel を最適化
        OptimizePlrblemPanel();
        
        // ConnectionPanel を最適化
        OptimizeConnectionPanel();
        
        Debug.Log("[PanelLayoutOptimizer] レイアウト最適化完了！");
        EditorUtility.DisplayDialog("完了", "パネルレイアウトを最適化しました。\n- ボタンは下部に配置\n- コンテンツはパネル内に収まります", "OK");
    }
    
    private static void OptimizeAIPanel()
    {
        var panel = FindPanel("AIPanel");
        if (panel == null) return;
        
        // VerticalLayoutGroup の設定
        var layoutGroup = panel.GetComponent<VerticalLayoutGroup>();
        if (layoutGroup != null)
        {
            Undo.RecordObject(layoutGroup, "Optimize AIPanel Layout");
            layoutGroup.childControlWidth = true;
            layoutGroup.childControlHeight = true;
            layoutGroup.childForceExpandWidth = true;
            layoutGroup.childForceExpandHeight = false; // 子要素を高さいっぱいに広げない
            EditorUtility.SetDirty(layoutGroup);
        }
        
        // HintButton を見つけてLayoutElementを追加
        var hintButton = FindChildRecursive(panel.transform, "HintButton");
        if (hintButton != null)
        {
            EnsureLayoutElement(hintButton.gameObject, minHeight: 60, flexibleHeight: 0);
        }
        
        // テキスト要素にflexibleHeightを設定（ボタンを押し下げるため）
        foreach (Transform child in panel.transform)
        {
            var tmp = child.GetComponent<TextMeshProUGUI>();
            if (tmp != null)
            {
                EnsureLayoutElement(child.gameObject, flexibleHeight: 1);
            }
            
            // ScrollViewがあれば、それにflexibleHeightを設定
            var scrollRect = child.GetComponent<ScrollRect>();
            if (scrollRect != null)
            {
                EnsureLayoutElement(child.gameObject, flexibleHeight: 1);
            }
        }
        
        Debug.Log("[PanelLayoutOptimizer] AIPanel 最適化完了");
    }
    
    private static void OptimizePlrblemPanel()
    {
        var panel = FindPanel("PlrblemPanel");
        if (panel == null) return;
        
        var layoutGroup = panel.GetComponent<VerticalLayoutGroup>();
        if (layoutGroup != null)
        {
            Undo.RecordObject(layoutGroup, "Optimize PlrblemPanel Layout");
            layoutGroup.childControlWidth = true;
            layoutGroup.childControlHeight = true;
            layoutGroup.childForceExpandWidth = true;
            layoutGroup.childForceExpandHeight = false;
            EditorUtility.SetDirty(layoutGroup);
        }
        
        // ButtonContainerを探す
        var buttonContainer = FindChildRecursive(panel.transform, "ButtonContainer");
        if (buttonContainer != null)
        {
            EnsureLayoutElement(buttonContainer.gameObject, minHeight: 60, flexibleHeight: 0);
        }
        
        // テキスト/スクロール部分にflexibleHeight
        foreach (Transform child in panel.transform)
        {
            if (buttonContainer != null && child == buttonContainer) continue;
            
            var tmp = child.GetComponent<TextMeshProUGUI>();
            var scrollRect = child.GetComponent<ScrollRect>();
            if (tmp != null || scrollRect != null)
            {
                EnsureLayoutElement(child.gameObject, flexibleHeight: 1);
            }
        }
        
        Debug.Log("[PanelLayoutOptimizer] PlrblemPanel 最適化完了");
    }
    
    private static void OptimizeConnectionPanel()
    {
        var panel = FindPanel("ConnectionPanel");
        if (panel == null) return;
        
        var layoutGroup = panel.GetComponent<VerticalLayoutGroup>();
        if (layoutGroup != null)
        {
            Undo.RecordObject(layoutGroup, "Optimize ConnectionPanel Layout");
            layoutGroup.childControlWidth = true;
            layoutGroup.childControlHeight = true;
            layoutGroup.childForceExpandWidth = true;
            layoutGroup.childForceExpandHeight = false;
            EditorUtility.SetDirty(layoutGroup);
        }
        
        // 接続図表示部分にflexibleHeightを設定
        foreach (Transform child in panel.transform)
        {
            var rawImage = child.GetComponent<RawImage>();
            if (rawImage != null)
            {
                EnsureLayoutElement(child.gameObject, flexibleHeight: 1);
            }
        }
        
        Debug.Log("[PanelLayoutOptimizer] ConnectionPanel 最適化完了");
    }
    
    private static GameObject FindPanel(string panelName)
    {
        var allObjects = Resources.FindObjectsOfTypeAll<GameObject>();
        foreach (var obj in allObjects)
        {
            if (obj.name == panelName && obj.scene.isLoaded)
            {
                return obj;
            }
        }
        Debug.LogWarning($"[PanelLayoutOptimizer] Panel not found: {panelName}");
        return null;
    }
    
    private static Transform FindChildRecursive(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name == name)
                return child;
            var result = FindChildRecursive(child, name);
            if (result != null)
                return result;
        }
        return null;
    }
    
    private static void EnsureLayoutElement(GameObject go, float minHeight = -1, float flexibleHeight = -1)
    {
        var layoutElement = go.GetComponent<LayoutElement>();
        if (layoutElement == null)
        {
            layoutElement = Undo.AddComponent<LayoutElement>(go);
        }
        else
        {
            Undo.RecordObject(layoutElement, "Configure LayoutElement");
        }
        
        if (minHeight >= 0)
        {
            layoutElement.minHeight = minHeight;
        }
        if (flexibleHeight >= 0)
        {
            layoutElement.flexibleHeight = flexibleHeight;
        }
        
        EditorUtility.SetDirty(layoutElement);
        Debug.Log($"[PanelLayoutOptimizer] LayoutElement configured on {go.name}: minHeight={minHeight}, flexibleHeight={flexibleHeight}");
    }
}
