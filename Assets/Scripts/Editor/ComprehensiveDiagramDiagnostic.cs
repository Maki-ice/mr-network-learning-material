using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;
using TryAR.PlantUML;
using System.Text;
using System.IO;

/// <summary>
/// 接続図表示の設定を詳細に診断するスクリプト
/// </summary>
public class ComprehensiveDiagramDiagnostic : MonoBehaviour
{
    [MenuItem("Tools/TryAR/Comprehensive Diagram Diagnostic")]
    public static void Execute()
    {
        var sb = new StringBuilder();
        sb.AppendLine("=== 接続図表示 包括診断 ===");
        sb.AppendLine($"Time: {System.DateTime.Now}");
        sb.AppendLine();

        // 1. PlantUMLRendererを探す
        sb.AppendLine("=== 1. PlantUMLRenderer検索 ===");
        var renderers = Resources.FindObjectsOfTypeAll<PlantUMLRenderer>();
        sb.AppendLine($"PlantUMLRenderer instances found: {renderers.Length}");
        
        foreach (var r in renderers)
        {
            if (r.gameObject.scene.name == null) continue; // プレハブを除外
            
            sb.AppendLine();
            sb.AppendLine($"  GameObject: {GetFullPath(r.gameObject)}");
            sb.AppendLine($"  Active: {r.gameObject.activeInHierarchy}");
            sb.AppendLine($"  targetDisplay: {(r.targetDisplay != null ? GetFullPath(r.targetDisplay.gameObject) : "NULL")}");
            sb.AppendLine($"  targetContainer: {(r.targetContainer != null ? r.targetContainer.name : "NULL (will use parent)")}");
            
            if (r.targetDisplay != null)
            {
                sb.AppendLine($"  targetDisplay.texture: {(r.targetDisplay.texture != null ? r.targetDisplay.texture.name : "NULL")}");
                sb.AppendLine($"  targetDisplay.color: {r.targetDisplay.color}");
                sb.AppendLine($"  targetDisplay.enabled: {r.targetDisplay.enabled}");
                sb.AppendLine($"  targetDisplay RectTransform:");
                var rt = r.targetDisplay.rectTransform;
                sb.AppendLine($"    anchorMin: {rt.anchorMin}");
                sb.AppendLine($"    anchorMax: {rt.anchorMax}");
                sb.AppendLine($"    sizeDelta: {rt.sizeDelta}");
                sb.AppendLine($"    anchoredPosition: {rt.anchoredPosition}");
                sb.AppendLine($"    rect: {rt.rect}");
            }
        }

        // 2. DiagramDisplayという名前のオブジェクトを探す
        sb.AppendLine();
        sb.AppendLine("=== 2. 'DiagramDisplay'オブジェクト検索 ===");
        var allObjects = Resources.FindObjectsOfTypeAll<GameObject>();
        int diagramDisplayCount = 0;
        
        foreach (var go in allObjects)
        {
            if (go.name == "DiagramDisplay" && go.scene.name != null)
            {
                diagramDisplayCount++;
                sb.AppendLine();
                sb.AppendLine($"  [{diagramDisplayCount}] Path: {GetFullPath(go)}");
                sb.AppendLine($"  Active: {go.activeInHierarchy}");
                
                var rawImage = go.GetComponent<RawImage>();
                if (rawImage != null)
                {
                    sb.AppendLine($"  RawImage: YES");
                    sb.AppendLine($"    texture: {(rawImage.texture != null ? rawImage.texture.name + " (" + rawImage.texture.width + "x" + rawImage.texture.height + ")" : "NULL")}");
                    sb.AppendLine($"    color: {rawImage.color}");
                    sb.AppendLine($"    enabled: {rawImage.enabled}");
                    sb.AppendLine($"    raycastTarget: {rawImage.raycastTarget}");
                    
                    var rt = rawImage.rectTransform;
                    sb.AppendLine($"    rect.width: {rt.rect.width}");
                    sb.AppendLine($"    rect.height: {rt.rect.height}");
                    sb.AppendLine($"    worldPosition: {rt.position}");
                }
                else
                {
                    sb.AppendLine($"  RawImage: NO");
                }
                
                var mcd = go.GetComponent<ManualConnectionDiagram>();
                if (mcd != null)
                {
                    sb.AppendLine($"  ManualConnectionDiagram: YES");
                }
                
                // 親のCanvas情報
                var canvas = go.GetComponentInParent<Canvas>();
                if (canvas != null)
                {
                    sb.AppendLine($"  Parent Canvas: {canvas.gameObject.name}");
                    sb.AppendLine($"    renderMode: {canvas.renderMode}");
                    sb.AppendLine($"    sortingOrder: {canvas.sortingOrder}");
                    sb.AppendLine($"    worldCamera: {(canvas.worldCamera != null ? canvas.worldCamera.name : "NULL")}");
                }
            }
        }
        sb.AppendLine($"Total 'DiagramDisplay' objects: {diagramDisplayCount}");

        // 3. ConnectionPanelを探す
        sb.AppendLine();
        sb.AppendLine("=== 3. 'ConnectionPanel'オブジェクト検索 ===");
        int connPanelCount = 0;
        
        foreach (var go in allObjects)
        {
            if (go.name == "ConnectionPanel" && go.scene.name != null)
            {
                connPanelCount++;
                sb.AppendLine();
                sb.AppendLine($"  [{connPanelCount}] Path: {GetFullPath(go)}");
                sb.AppendLine($"  Active: {go.activeInHierarchy}");
                
                var rt = go.GetComponent<RectTransform>();
                if (rt != null)
                {
                    sb.AppendLine($"  RectTransform rect: {rt.rect.width} x {rt.rect.height}");
                    sb.AppendLine($"  worldPosition: {rt.position}");
                }
                
                // 子のRawImageを列挙
                var rawImages = go.GetComponentsInChildren<RawImage>(true);
                sb.AppendLine($"  Child RawImages: {rawImages.Length}");
                foreach (var ri in rawImages)
                {
                    sb.AppendLine($"    - {ri.gameObject.name}: active={ri.gameObject.activeInHierarchy}, texture={(ri.texture != null ? ri.texture.name : "NULL")}");
                }
            }
        }
        sb.AppendLine($"Total 'ConnectionPanel' objects: {connPanelCount}");

        // 4. ExercisePanelControllerの状態
        sb.AppendLine();
        sb.AppendLine("=== 4. ExercisePanelController ===");
        var epc = Object.FindFirstObjectByType<TryAR.ExerciseManage.ExercisePanelController>();
        if (epc != null)
        {
            sb.AppendLine($"  Found on: {GetFullPath(epc.gameObject)}");
            
            // SerializedObjectでプライベートフィールドを読む
            SerializedObject so = new SerializedObject(epc);
            
            var diagramImageProp = so.FindProperty("_diagramImage");
            if (diagramImageProp != null && diagramImageProp.objectReferenceValue != null)
            {
                var img = diagramImageProp.objectReferenceValue as RawImage;
                sb.AppendLine($"  _diagramImage: {GetFullPath(img.gameObject)}");
            }
            else
            {
                sb.AppendLine($"  _diagramImage: NULL or not found");
            }
            
            var diagramRendererProp = so.FindProperty("_diagramRenderer");
            if (diagramRendererProp != null && diagramRendererProp.objectReferenceValue != null)
            {
                var renderer = diagramRendererProp.objectReferenceValue as PlantUMLRenderer;
                sb.AppendLine($"  _diagramRenderer: {GetFullPath(renderer.gameObject)}");
            }
            else
            {
                sb.AppendLine($"  _diagramRenderer: NULL or not found");
            }
        }
        else
        {
            sb.AppendLine("  NOT FOUND");
        }

        // 保存
        string path = Path.Combine(Application.dataPath, "ComprehensiveDiagramDiagnostic.txt");
        File.WriteAllText(path, sb.ToString());
        Debug.Log($"Diagnostic saved to {path}");
        Debug.Log(sb.ToString());
        
        // ファイルを開く
        EditorUtility.RevealInFinder(path);
    }

    private static string GetFullPath(GameObject go)
    {
        string path = go.name;
        Transform t = go.transform.parent;
        while (t != null)
        {
            path = t.name + "/" + path;
            t = t.parent;
        }
        return path;
    }
}
