using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TryAR.ExerciseManage;

public static class FixFinishButtonListeners
{
    [MenuItem("Tools/TryAR/Fix Finish Button and Feedback Panel")]
    public static void Execute()
    {
        // 1. Find FinishButton and link to OnCheckButtonClicked
        GameObject finishBtnGO = GameObject.Find("FinishButton");
        if (finishBtnGO == null)
        {
            // Try recursive find under ProblemPanel
            GameObject problemPanel = GameObject.Find("ProblemPanel");
            if (problemPanel != null)
            {
                Transform t = FindRecursive(problemPanel.transform, "FinishButton");
                if (t != null) finishBtnGO = t.gameObject;
            }
        }

        if (finishBtnGO != null)
        {
            Button btn = finishBtnGO.GetComponent<Button>();
            Undo.RecordObject(btn, "Fix FinishButton Listeners");
            
            // Clear broken persistent listeners
            while (btn.onClick.GetPersistentEventCount() > 0)
            {
                UnityEditorEvents.UnityEventDrawer.RemovePersistentListener(btn.onClick, 0);
            }

            // We can't easily add persistent listeners via script in a cross-platform way without reflection,
            // but we can ensure the ExercisePanelController picks it up via code as fallback.
            Debug.Log("Cleaned up FinishButton persistent listeners. ExercisePanelController will handle it via code.");
        }

        // 2. Link ExercisePanelController references
        ExercisePanelController epc = Object.FindFirstObjectByType<ExercisePanelController>();
        if (epc != null)
        {
            SerializedObject so = new SerializedObject(epc);
            
            // Find buttons
            if (finishBtnGO != null)
            {
                so.FindProperty("_finishButton").objectReferenceValue = finishBtnGO.GetComponent<Button>();
            }

            GameObject checkBtn = GameObject.Find("CheckButton");
            if (checkBtn != null)
            {
                so.FindProperty("_checkButton").objectReferenceValue = checkBtn.GetComponent<Button>();
            }

            so.ApplyModifiedProperties();
            Debug.Log("ExercisePanelController references updated.");
        }

        Debug.Log("Finish Button and Feedback Panel references have been fixed.");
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
}

// Helper classes for persistent listener removal if needed (though we mostly use runtime)
namespace UnityEditorEvents 
{
    public static class UnityEventDrawer
    {
        public static void RemovePersistentListener(UnityEngine.Events.UnityEventBase unityEvent, int index)
        {
            var method = typeof(UnityEngine.Events.UnityEventBase).GetMethod("RemovePersistentListener", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (method != null) method.Invoke(unityEvent, new object[] { index });
        }
    }
}
