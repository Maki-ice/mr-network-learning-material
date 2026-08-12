using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using TryAR.PlantUML;

namespace TryAR.ExerciseManage
{
    /// <summary>
    /// ネットワーク演習中にLLMからヒントを取得する機能を提供するマネージャー
    /// PlantUMLコードを含むプロンプトを構築し、APIにリクエストを送信します
    /// </summary>
    public class AIHintManager : BaseLLMManager
{
    [Header("Dependencies")]
    [SerializeField] private NetworkExerciseManager _exerciseManager;
    [SerializeField] private NetworkDiagramExporter _diagramExporter;

    [Header("UI References")]
    [SerializeField] private TextMeshProUGUI _hintDisplayText;
    [SerializeField] private Button _requestHintButton;
    [SerializeField] private GameObject _loadingIndicator;

    [Header("Public Demo")]
    [TextArea(4, 8)]
    [SerializeField] private string _publicDemoHint =
        "この公開デモではAI APIを使用していません。\n" +
        "本来は、現在の接続状況に応じたヒントがここに表示されます。\n\n" +
        "表示例：ONUのLANポートとルーターのWANポートが接続されているか確認してみましょう。";

    [Header("Prompt Settings")]
    [Tooltip("システムプロンプトファイル名")]
    [SerializeField] private string _systemPromptFileName = "system_prompt.txt";
    
    [Tooltip("演習説明ファイル名")]
    [SerializeField] private string _exerciseDescriptionFileName = "exercise_description.txt";
    
    [Tooltip("デバイス・トポロジー説明ファイル名")]
    [SerializeField] private string _deviceDescriptionFileName = "device_descriptions.txt";

    // Fallback Prompts (HideInInspector - ファイルが見つからない場合に使用)
    [HideInInspector]
    [TextArea(3, 10)]
    [SerializeField] private string _fallbackExerciseDescription = @"光回線を使用したインターネット接続環境を構築してください。
正しい接続順序: SC(光コンセント) → ONU → ルーター
使用ケーブル: 光ファイバーケーブル、LANケーブル";

    [HideInInspector]
    [TextArea(5, 15)]
    [SerializeField] private string _fallbackSystemPrompt = @"あなたはネットワーク構築の教育アシスタントです。
初心者にもわかりやすい日本語でヒントを提供してください。
正解構成と現在構成の差分を見て、不足・誤接続・ケーブル種別の違いを優先して指摘してください。
ヒントは1つだけに絞り、同じ内容の繰り返しを避けてください。
例え話は必要な場合だけ使い、次に確認することが分かるように伝えてください。";

    [HideInInspector]
    [TextArea(5, 15)]
    [SerializeField] private string _fallbackDeviceDescription = @"## デバイスの役割
- SC（光コンセント）: 壁に設置された光回線の入り口
- ONU: 光信号をデジタル信号に変換する終端装置
- ルーター: ネットワークを管理し、IPアドレスを割り当てる
- PC: エンドユーザーのコンピュータ

## 正しいトポロジー構造
インターネット → SC → ONU → ルーター → PC";

    // 状態管理
    private int _hintRequestCount = 0;
    private int _lastHintConnectionCount = 0;  // 前回ヒント時の正解接続数
    private int _lastHintTotalConnections = 0; // 前回ヒント時の総接続数
    private string _deviceDescription = "";
    private string _exerciseDescription = "";

    // 基底クラス用のタグ
    protected override string Tag => "[AIHintManager]";

    // AI有効/無効フラグ（研究評価用）
    private static bool _isAIEnabled = true;

    /// <summary>
    /// AI機能の有効/無効を取得・設定
    /// </summary>
    public static bool IsAIEnabled
    {
        get => _isAIEnabled;
        set
        {
            _isAIEnabled = value;
            Debug.Log($"[AIHintManager] AI機能: {(_isAIEnabled ? "有効" : "無効")}");
        }
    }

    #region Unity Lifecycle

    private void AutoCorrectTextReference()
    {
        if (_hintDisplayText != null && _hintDisplayText.transform.parent != null)
        {
            var parent = _hintDisplayText.transform.parent;
            var allTexts = parent.GetComponentsInChildren<TextMeshProUGUI>(true);
            if (allTexts.Length >= 2)
            {
                bool isLikelyTitle = _hintDisplayText.gameObject.name.ToLower().Contains("title");
                if (!isLikelyTitle)
                {
                    foreach (var t in allTexts)
                    {
                        if (t != _hintDisplayText && t.fontSize < _hintDisplayText.fontSize)
                        {
                            isLikelyTitle = true; break;
                        }
                    }
                }
                if (isLikelyTitle)
                {
                    foreach (var t in allTexts)
                    {
                        if (t != _hintDisplayText && (!t.gameObject.name.ToLower().Contains("title") || t.fontSize < _hintDisplayText.fontSize))
                        {
                            _hintDisplayText = t;
                            break;
                        }
                    }
                }
            }
        }
    }

    private void Start()
    {
        AutoCorrectTextReference();
        LoadPromptFiles();

        // ボタンイベントの設定
        SetupButtonListeners();

        // 初期状態でローディングインジケーターを非表示
        if (_loadingIndicator != null)
        {
            _loadingIndicator.SetActive(false);
        }

        // 依存関係の自動取得
        if (_exerciseManager == null)
            _exerciseManager = FindFirstObjectByType<NetworkExerciseManager>();
        
        if (_diagramExporter == null)
            _diagramExporter = FindFirstObjectByType<NetworkDiagramExporter>();
    }

    private void OnDestroy()
    {
        RemoveButtonListeners();
    }

    #endregion

    #region Button Listeners

    private void SetupButtonListeners()
    {
        if (_requestHintButton != null)
            _requestHintButton.onClick.AddListener(OnRequestHint);
    }

    private void RemoveButtonListeners()
    {
        if (_requestHintButton != null)
            _requestHintButton.onClick.RemoveListener(OnRequestHint);
    }

    #endregion

    #region Config Loading

    /// <summary>
    /// プロンプトファイルを読み込む
    /// </summary>
    private void LoadPromptFiles()
    {
        // システムプロンプトを読み込み（基底クラスのメソッドを使用）
        LoadSystemPrompt(_systemPromptFileName, _fallbackSystemPrompt);

        // 演習説明を読み込み
        _exerciseDescription = LLMApiHelper.LoadTextFile(_configFolderName, _exerciseDescriptionFileName, Tag);
        if (string.IsNullOrEmpty(_exerciseDescription))
        {
            _exerciseDescription = _fallbackExerciseDescription;
            Debug.Log($"{Tag} 演習説明: フォールバック値を使用");
        }
        else
        {
            Debug.Log($"{Tag} 演習説明を読み込みました: {_exerciseDescriptionFileName}");
        }

        // デバイス・トポロジー説明を読み込み
        _deviceDescription = LLMApiHelper.LoadTextFile(_configFolderName, _deviceDescriptionFileName, Tag);
        if (string.IsNullOrEmpty(_deviceDescription))
        {
            _deviceDescription = _fallbackDeviceDescription;
            Debug.Log($"{Tag} デバイス説明: フォールバック値を使用");
        }
        else
        {
            Debug.Log($"{Tag} デバイス説明を読み込みました: {_deviceDescriptionFileName}");
        }
    }

    #endregion

    /// <summary>
    /// ヒントボタン押下時に呼ばれるメソッド
    /// </summary>
    public void OnRequestHint()
    {
        _hintRequestCount++;
        SetHintLoadingState(false);
        DisplayAndLogHintResponse(_publicDemoHint);
    }

    private IEnumerator RequestHintCoroutine()
    {
        _isRequesting = true;
        _hintRequestCount++;

        // 時間計測開始
        float startTime = Time.realtimeSinceStartup;

        // UIの更新
        SetHintLoadingState(true);
        DisplayHint("ヒントを取得中...");

        // 現在の接続状態を取得
        var currentConnections = _exerciseManager.GetCurrentConnections();
        
        // 現在の接続状態のPlantUMLコードを生成
        string currentUML = _diagramExporter.GetPlantUMLCode(_exerciseManager.allDevices, currentConnections);

        // 正解接続のPlantUMLコードを生成
        string answerUML = _diagramExporter.GetAnswerKeyPlantUMLCode(_exerciseManager.answerKey);

        // 正解接続かどうか判定
        bool isCompleted = _exerciseManager.CheckCompletion(currentConnections);

        // 正しい接続数を取得
        int correctCount = _exerciseManager.GetCorrectConnectionCount(currentConnections);

        // プロンプトを構築（正解UMLを含む）
        string prompt = BuildUserPrompt(currentUML, answerUML, currentConnections.Count, correctCount, _exerciseManager.answerKey.Count, isCompleted);

        // ログにヒント要求を記録
        if (ExerciseLogger.Instance != null)
        {
            ExerciseLogger.Instance.LogHintRequest(prompt, currentConnections, currentUML, answerUML);
        }

        Debug.Log($"{Tag} プロンプト構築完了:\n{prompt}");

        // 公開版のオフライン学習支援を実行
        yield return SendLLMRequestAsync(prompt, 160, 0.4f, 
            (response) => {
                // 応答時間を計算
                float responseTime = Time.realtimeSinceStartup - startTime;
                Debug.Log($"{Tag} Offline Response Time: {responseTime:F2}s");
                
                // ログにAIレスポンスと応答時間を記録
                DisplayAndLogHintResponse(response, responseTime);
            },
            (error) => {
                float responseTime = Time.realtimeSinceStartup - startTime;
                DisplayAndLogHintResponse(error, responseTime);
            }
        );

        // UIの更新
        SetHintLoadingState(false);
        _isRequesting = false;
    }

    private void DisplayAndLogHintResponse(string text, float responseTimeSeconds = 0f)
    {
        DisplayHint(text);

        var logger = ExerciseLogger.Instance;
        if (logger == null || !logger.IsSessionActive)
        {
            return;
        }

        if (logger.CurrentSession == null ||
            logger.CurrentSession.hintRecords == null ||
            logger.CurrentSession.hintRecords.Count == 0)
        {
            logger.LogHintRequest();
        }

        logger.LogHintResponse(text, responseTimeSeconds);
    }

    /// <summary>
    /// ユーザープロンプトを構築
    /// </summary>
    private string BuildUserPrompt(string currentUML, string answerUML, int connectionCount, int correctConnectionCount, int requiredConnectionCount, bool isCompleted)
    {
        StringBuilder sb = new StringBuilder();
        bool hasPreviousHint = _hintRequestCount > 1;
        int progressCorrect = hasPreviousHint
            ? correctConnectionCount - _lastHintConnectionCount
            : 0;
        int progressTotal = hasPreviousHint
            ? connectionCount - _lastHintTotalConnections
            : 0;
        bool stateChanged = hasPreviousHint &&
            (correctConnectionCount != _lastHintConnectionCount || connectionCount != _lastHintTotalConnections);
        var connectionEvents = ExerciseLogger.Instance?.CurrentSession?.connectionEvents;
        AIHintStageDecision stageDecision = AIHintScaffoldingPolicy.Decide(
            _hintRequestCount,
            isCompleted,
            hasPreviousHint,
            stateChanged,
            progressCorrect,
            connectionEvents);

        sb.AppendLine("## 演習課題");
        sb.AppendLine(_exerciseDescription);
        sb.AppendLine();

        sb.AppendLine("## ネットワーク基礎知識（トポロジー情報）");
        sb.AppendLine(_deviceDescription);
        sb.AppendLine();

        sb.AppendLine("## 正解の接続構成 (PlantUML形式)");
        sb.AppendLine("```plantuml");
        sb.AppendLine(answerUML);
        sb.AppendLine("```");
        sb.AppendLine();

        sb.AppendLine("## 現在のユーザー接続状態 (PlantUML形式)");
        sb.AppendLine("```plantuml");
        sb.AppendLine(currentUML);
        sb.AppendLine("```");
        sb.AppendLine();

        sb.AppendLine("## ユーザーの状況");
        if (isCompleted)
        {
            sb.AppendLine("- 【演習完了】すべての接続が正解と一致しています。ユーザーは課題をクリアしました！");
        }
        else
        {
            sb.AppendLine($"- 状態: 未完了 / 構築中");
        }
        sb.AppendLine($"- 接続状況: {connectionCount}本中、{correctConnectionCount}本が正解のケーブルです");
        sb.AppendLine($"- 目標接続数: {requiredConnectionCount}本");
        sb.AppendLine($"- ヒント要求回数: {_hintRequestCount}回目");
        sb.AppendLine($"- 間違え回数: {_exerciseManager.ErrorCount}回");
        
        // 2回目以降のヒントで進展情報を追加
        if (hasPreviousHint)
        {
            if (progressCorrect > 0)
            {
                sb.AppendLine($"- 【進展あり】前回のヒントから正解の接続が{progressCorrect}本増えました！ほめてあげてください。");
            }
            else if (progressTotal > 0)
            {
                sb.AppendLine($"- 【試行中】前回のヒントから{progressTotal}本の接続を試みています。");
            }
            else
            {
                sb.AppendLine($"- 前回のヒントから接続の変化はありません。");
            }
        }

        sb.AppendLine();
        sb.Append(AIHintScaffoldingPolicy.BuildControlBlock(stageDecision));

        // 今回の接続数を記録（次回のヒント用）
        _lastHintConnectionCount = correctConnectionCount;
        _lastHintTotalConnections = connectionCount;

        sb.AppendLine();

        sb.AppendLine("## 指示");
        if (isCompleted)
        {
            sb.AppendLine("ユーザーはすでに正解の状態に到達しています。");
            sb.AppendLine("もしユーザーがまだ不安そうであれば、「完璧です」「すべての接続が正しいです」と称賛し、自信を持たせてください。");
            sb.AppendLine("これ以上の修正は必要ないことを伝えてください。");
            sb.AppendLine();
            sb.AppendLine("【重要な出力ルール】");
            sb.AppendLine("- 出力は50文字以内に収めること");
        }
        else
        {
            sb.AppendLine("正解構成と現在状態の差分を分析し、「今回のヒント制御」に厳密に従ってください。");
            sb.AppendLine("未解決の接続を1件だけ扱い、その段階で許可された情報だけを使ってヒント本文を生成してください。");
        }

        // ヒント履歴コンテキスト（繰り返しを避けるため）
        if (_hintRequestCount > 1 && ExerciseLogger.Instance?.CurrentSession?.hintRecords != null)
        {
            var hintRecords = ExerciseLogger.Instance.CurrentSession.hintRecords;
            int startIndex = Mathf.Max(0, hintRecords.Count - 3);
            if (hintRecords.Count > startIndex)
            {
                sb.AppendLine();
                sb.AppendLine("## 過去のヒント履歴（繰り返しを避けてください）");
                for (int i = startIndex; i < hintRecords.Count; i++)
                {
                    var record = hintRecords[i];
                    if (!string.IsNullOrEmpty(record.response))
                    {
                        // 長すぎる場合は最初の100文字のみ
                        string shortResponse = record.response.Length > 100 
                            ? record.response.Substring(0, 100) + "..." 
                            : record.response;
                        sb.AppendLine($"- 過去のヒント{i + 1}: {shortResponse}");
                    }
                }
            }
        }

        return sb.ToString();
    }


    #region UI Methods
    private void DisplayHint(string hint)
    {
        DisplayText(_hintDisplayText, hint, "Hint");
    }

    /// <summary>
    /// ローディング状態の切り替え
    /// </summary>
    private void SetHintLoadingState(bool isLoading)
    {
        SetLoadingState(_loadingIndicator, isLoading);
    }

    #endregion
}
}
