using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;
using TryAR.ExerciseManage;

/// <summary>
/// AIHintManagerのUI設定を自動化するエディタスクリプト
/// </summary>
public class AIHintManagerSetupWindow : EditorWindow
{
    private GameObject buttonCorrectionPanel;
    private AIHintManager aiHintManager;

    [MenuItem("Tools/AIHint Manager Setup")]
    public static void ShowWindow()
    {
        GetWindow<AIHintManagerSetupWindow>("AIHint Manager Setup");
    }

    private void OnGUI()
    {
        GUILayout.Label("AIHintManager UI Setup", EditorStyles.boldLabel);
        GUILayout.Space(10);

        // ButtonCorrection パネルの選択
        buttonCorrectionPanel = (GameObject)EditorGUILayout.ObjectField(
            "ButtonCorrection Panel",
            buttonCorrectionPanel,
            typeof(GameObject),
            true
        );

        // AIHintManager の選択
        aiHintManager = (AIHintManager)EditorGUILayout.ObjectField(
            "AIHintManager",
            aiHintManager,
            typeof(AIHintManager),
            true
        );

        GUILayout.Space(20);

        // 自動検索ボタン
        if (GUILayout.Button("シーンから自動検索"))
        {
            AutoFindComponents();
        }

        GUILayout.Space(10);

        // セットアップボタン
        EditorGUI.BeginDisabledGroup(buttonCorrectionPanel == null);
        if (GUILayout.Button("UI コンポーネントを作成"))
        {
            CreateUIComponents();
        }
        EditorGUI.EndDisabledGroup();

        GUILayout.Space(20);
        GUILayout.Label("手順:", EditorStyles.boldLabel);
        GUILayout.Label("1. 'シーンから自動検索' をクリック");
        GUILayout.Label("2. ButtonCorrectionとAIHintManagerが設定されていることを確認");
        GUILayout.Label("3. 'UI コンポーネントを作成' をクリック");
        GUILayout.Label("4. シーンを保存");
    }

    private void AutoFindComponents()
    {
        // ButtonCorrection を検索
        var allObjects = FindObjectsByType<RectTransform>(FindObjectsSortMode.None);
        foreach (var rt in allObjects)
        {
            if (rt.gameObject.name.Contains("ButtonCorrection"))
            {
                buttonCorrectionPanel = rt.gameObject;
                Debug.Log($"[Setup] ButtonCorrection found: {rt.gameObject.name}");
                break;
            }
        }

        // AIHintManager を検索
        aiHintManager = Object.FindFirstObjectByType<AIHintManager>();
        if (aiHintManager != null)
        {
            Debug.Log($"[Setup] AIHintManager found: {aiHintManager.gameObject.name}");
        }
        else
        {
            // AIHintManager が見つからない場合、AiManagerオブジェクトに追加を提案
            var aiManagerObj = GameObject.Find("AiManager");
            if (aiManagerObj != null)
            {
                if (EditorUtility.DisplayDialog("AIHintManager not found",
                    "AIHintManager コンポーネントが見つかりません。\nAiManager オブジェクトに追加しますか?",
                    "追加する", "キャンセル"))
                {
                    aiHintManager = aiManagerObj.AddComponent<AIHintManager>();
                    Debug.Log("[Setup] AIHintManager を AiManager に追加しました");
                }
            }
        }

        Repaint();
    }

    private void CreateUIComponents()
    {
        if (buttonCorrectionPanel == null)
        {
            EditorUtility.DisplayDialog("Error", "ButtonCorrection Panel を設定してください", "OK");
            return;
        }

        Undo.RegisterCompleteObjectUndo(buttonCorrectionPanel, "Create AIHint UI Components");

        // 1. HintText を作成
        GameObject hintTextObj = CreateOrFind("HintText", buttonCorrectionPanel.transform);
        RectTransform hintTextRect = hintTextObj.GetComponent<RectTransform>();
        if (hintTextRect == null) hintTextRect = hintTextObj.AddComponent<RectTransform>();

        // RectTransform 設定
        hintTextRect.anchorMin = new Vector2(0.5f, 0.7f);
        hintTextRect.anchorMax = new Vector2(0.5f, 0.7f);
        hintTextRect.anchoredPosition = Vector2.zero;
        hintTextRect.sizeDelta = new Vector2(160, 80);

        // TextMeshProUGUI を追加
        TextMeshProUGUI hintText = hintTextObj.GetComponent<TextMeshProUGUI>();
        if (hintText == null) hintText = hintTextObj.AddComponent<TextMeshProUGUI>();
        hintText.text = "ヒントがここに表示されます";
        hintText.fontSize = 12;
        hintText.alignment = TextAlignmentOptions.TopLeft;
        hintText.color = Color.white;
        hintText.enableWordWrapping = true;
        hintText.raycastTarget = false;

        // 2. HintRequestButton を作成 (既存のPokeButtonをコピーするか、新規作成)
        GameObject hintButtonObj = CreateOrFind("HintRequestButton", buttonCorrectionPanel.transform);
        RectTransform hintButtonRect = hintButtonObj.GetComponent<RectTransform>();
        if (hintButtonRect == null) hintButtonRect = hintButtonObj.AddComponent<RectTransform>();

        hintButtonRect.anchorMin = new Vector2(0.5f, 0.2f);
        hintButtonRect.anchorMax = new Vector2(0.5f, 0.2f);
        hintButtonRect.anchoredPosition = new Vector2(50, 0);
        hintButtonRect.sizeDelta = new Vector2(60, 30);

        // Button コンポーネントを追加
        Button hintButton = hintButtonObj.GetComponent<Button>();
        if (hintButton == null) hintButton = hintButtonObj.AddComponent<Button>();

        // ボタンのビジュアル用 Image
        Image buttonImage = hintButtonObj.GetComponent<Image>();
        if (buttonImage == null) buttonImage = hintButtonObj.AddComponent<Image>();
        buttonImage.color = new Color(0.2f, 0.6f, 0.9f, 1f);

        // ボタンテキスト
        GameObject buttonTextObj = CreateOrFind("Text", hintButtonObj.transform);
        RectTransform buttonTextRect = buttonTextObj.GetComponent<RectTransform>();
        if (buttonTextRect == null) buttonTextRect = buttonTextObj.AddComponent<RectTransform>();
        buttonTextRect.anchorMin = Vector2.zero;
        buttonTextRect.anchorMax = Vector2.one;
        buttonTextRect.offsetMin = Vector2.zero;
        buttonTextRect.offsetMax = Vector2.zero;

        TextMeshProUGUI buttonText = buttonTextObj.GetComponent<TextMeshProUGUI>();
        if (buttonText == null) buttonText = buttonTextObj.AddComponent<TextMeshProUGUI>();
        buttonText.text = "ヒント";
        buttonText.fontSize = 14;
        buttonText.alignment = TextAlignmentOptions.Center;
        buttonText.color = Color.white;

        // 3. LoadingIndicator を作成
        GameObject loadingObj = CreateOrFind("LoadingIndicator", buttonCorrectionPanel.transform);
        RectTransform loadingRect = loadingObj.GetComponent<RectTransform>();
        if (loadingRect == null) loadingRect = loadingObj.AddComponent<RectTransform>();

        loadingRect.anchorMin = new Vector2(0.5f, 0.5f);
        loadingRect.anchorMax = new Vector2(0.5f, 0.5f);
        loadingRect.anchoredPosition = Vector2.zero;
        loadingRect.sizeDelta = new Vector2(100, 30);

        // ローディングテキスト
        TextMeshProUGUI loadingText = loadingObj.GetComponent<TextMeshProUGUI>();
        if (loadingText == null) loadingText = loadingObj.AddComponent<TextMeshProUGUI>();
        loadingText.text = "読み込み中...";
        loadingText.fontSize = 14;
        loadingText.alignment = TextAlignmentOptions.Center;
        loadingText.color = Color.yellow;

        // 初期状態で非表示
        loadingObj.SetActive(false);

        // 4. AIHintManager に参照を設定
        if (aiHintManager != null)
        {
            SerializedObject so = new SerializedObject(aiHintManager);
            
            SerializedProperty hintDisplayTextProp = so.FindProperty("hintDisplayText");
            SerializedProperty requestHintButtonProp = so.FindProperty("requestHintButton");
            SerializedProperty loadingIndicatorProp = so.FindProperty("loadingIndicator");

            if (hintDisplayTextProp != null)
                hintDisplayTextProp.objectReferenceValue = hintText;
            if (requestHintButtonProp != null)
                requestHintButtonProp.objectReferenceValue = hintButton;
            if (loadingIndicatorProp != null)
                loadingIndicatorProp.objectReferenceValue = loadingObj;

            so.ApplyModifiedProperties();
            Debug.Log("[Setup] AIHintManager の参照を設定しました");
        }

        EditorUtility.SetDirty(buttonCorrectionPanel);

        EditorUtility.DisplayDialog("Complete", 
            "UI コンポーネントを作成しました!\n\n" +
            "作成されたオブジェクト:\n" +
            "- HintText (テキスト表示)\n" +
            "- HintRequestButton (ヒント要求ボタン)\n" +
            "- LoadingIndicator (ローディング表示)\n\n" +
            "シーンを保存してください。",
            "OK");
    }

    private GameObject CreateOrFind(string name, Transform parent)
    {
        Transform existing = parent.Find(name);
        if (existing != null)
        {
            return existing.gameObject;
        }

        GameObject newObj = new GameObject(name);
        newObj.transform.SetParent(parent, false);
        Undo.RegisterCreatedObjectUndo(newObj, "Create " + name);
        return newObj;
    }
}
