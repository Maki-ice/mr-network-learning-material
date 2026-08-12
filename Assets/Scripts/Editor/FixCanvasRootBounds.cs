using UnityEngine;
using UnityEditor;
using UnityEngine.UI;

public class FixCanvasRootBounds : MonoBehaviour
{
    [MenuItem("Tools/TryAR/Fix Canvas Root Bounds")]
    public static void Execute()
    {
        GameObject canvasRoot = GameObject.Find("CanvasRoot");
        if (canvasRoot == null)
        {
            Debug.LogError("CanvasRoot not found!");
            return;
        }

        RectTransform rt = canvasRoot.GetComponent<RectTransform>();
        Undo.RecordObject(rt, "Fix CanvasRoot Size");
        
        // Calculate new width: 600 (Problem) + 500 (AI) + 500 (Connection) + Spacing/Padding
        // Let's use 1700 for some safety margin
        rt.sizeDelta = new Vector2(1700, 600);
        
        // Check HorizontalLayoutGroup
        HorizontalLayoutGroup hlg = canvasRoot.GetComponent<HorizontalLayoutGroup>();
        if (hlg != null)
        {
            Undo.RecordObject(hlg, "Adjust Layout Group");
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            hlg.spacing = 50f; // Add some spacing between panels
            hlg.padding = new RectOffset(50, 50, 0, 0);
        }

        // Ensure Poke Interaction is covering the new area
        // Based on the dump, it has anchors 0-1, so it should be automatic.
        // But we should double check if the Surface child also fits.
        Transform poke = canvasRoot.transform.Find("ISDK_PokeInteraction");
        if (poke != null)
        {
            RectTransform pokeRT = poke.GetComponent<RectTransform>();
            Undo.RecordObject(pokeRT, "Reset Poke Anchors");
            pokeRT.anchorMin = Vector2.zero;
            pokeRT.anchorMax = Vector2.one;
            pokeRT.sizeDelta = Vector2.zero;
            pokeRT.localPosition = Vector3.zero;
        }

        Debug.Log("CanvasRoot bounds updated to 1700x600. Please check the panels layout in the scene.");
    }
}
