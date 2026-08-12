using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TryAR.ExerciseManage;

/// <summary>
/// FinishButtonをExercisePanelControllerに正しくリンクするエディタスクリプト
/// </summary>
public static class LinkFinishButton
{
    [MenuItem("Tools/TryAR/Link Finish Button to Controller")]
    public static void Execute()
    {
        // ExercisePanelControllerを探す
        ExercisePanelController epc = Object.FindFirstObjectByType<ExercisePanelController>();
        if (epc == null)
        {
            Debug.LogError("ExercisePanelController not found in scene!");
            return;
        }

        // FinishButtonを探す
        GameObject finishBtnGO = null;
        Transform problemPanel = FindRecursive(epc.transform, "ProblemPanel");
        if (problemPanel != null)
        {
            Transform btn = FindRecursive(problemPanel, "FinishButton");
            if (btn != null) finishBtnGO = btn.gameObject;
        }

        if (finishBtnGO == null)
        {
            // フォールバック: シーン全体から検索
            finishBtnGO = GameObject.Find("FinishButton");
        }

        if (finishBtnGO == null)
        {
            Debug.LogError("FinishButton not found!");
            return;
        }

        Button finishBtn = finishBtnGO.GetComponent<Button>();
        if (finishBtn == null)
        {
            Debug.LogError("FinishButton doesn't have Button component!");
            return;
        }

        // SerializedObjectでコントローラーを編集
        SerializedObject so = new SerializedObject(epc);
        var finishButtonProp = so.FindProperty("_finishButton");
        
        if (finishButtonProp != null)
        {
            Undo.RecordObject(epc, "Link FinishButton");
            finishButtonProp.objectReferenceValue = finishBtn;
            so.ApplyModifiedProperties();
            Debug.Log($"Successfully linked FinishButton: {finishBtnGO.name}");
        }
        else
        {
            Debug.LogError("_finishButton property not found on ExercisePanelController!");
        }

        // FinishButtonのPersistent Listenersをクリア（壊れたリスナーを削除）
        // これはランタイムでコードから追加されるため、Inspector上の設定は不要
        Debug.Log("Note: FinishButton listeners will be set up automatically by ExercisePanelController at runtime.");
        Debug.Log("If persistent listeners are broken, manually clear them in the Inspector.");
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
