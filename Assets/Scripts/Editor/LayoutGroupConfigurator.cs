using UnityEngine;
using UnityEngine.UI;
using UnityEditor;

/// <summary>
/// LayoutGroupのchildControl設定を一括変更するエディタツール
/// </summary>
public class LayoutGroupConfigurator : EditorWindow
{
    [MenuItem("Tools/Configure Layout Groups")]
    public static void ConfigureLayoutGroups()
    {
        // PlrblemPanel
        ConfigurePanel("PlrblemPanel");
        
        // AIPanel
        ConfigurePanel("AIPanel");
        
        // ConnectionPanel
        ConfigurePanel("ConnectionPanel");
        
        Debug.Log("[LayoutGroupConfigurator] All panels configured with childControl enabled!");
        EditorUtility.DisplayDialog("完了", "LayoutGroupの設定を変更しました。\n- childControlWidth: true\n- childControlHeight: true", "OK");
    }
    
    private static void ConfigurePanel(string panelName)
    {
        var panel = GameObject.Find(panelName);
        if (panel == null)
        {
            // 再帰的に探す
            var allObjects = Resources.FindObjectsOfTypeAll<GameObject>();
            foreach (var obj in allObjects)
            {
                if (obj.name == panelName && obj.scene.isLoaded)
                {
                    panel = obj;
                    break;
                }
            }
        }
        
        if (panel != null)
        {
            var layoutGroup = panel.GetComponent<VerticalLayoutGroup>();
            if (layoutGroup != null)
            {
                Undo.RecordObject(layoutGroup, "Configure LayoutGroup");
                layoutGroup.childControlWidth = true;
                layoutGroup.childControlHeight = true;
                EditorUtility.SetDirty(layoutGroup);
                Debug.Log($"[LayoutGroupConfigurator] {panelName}: childControlWidth/Height enabled");
            }
            else
            {
                Debug.LogWarning($"[LayoutGroupConfigurator] {panelName}: VerticalLayoutGroup not found");
            }
        }
        else
        {
            Debug.LogWarning($"[LayoutGroupConfigurator] Panel not found: {panelName}");
        }
    }
}
