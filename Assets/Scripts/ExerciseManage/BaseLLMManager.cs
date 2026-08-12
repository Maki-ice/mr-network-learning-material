using System.Collections;
using TMPro;
using UnityEngine;

namespace TryAR.ExerciseManage
{
    /// <summary>
    /// 公開版のオフライン学習支援基底クラス。
    /// APIエンドポイント、認証情報、外部通信を持たず、既存UIへ固定応答を返す。
    /// </summary>
    public abstract class BaseLLMManager : MonoBehaviour
    {
        [Header("Offline Config")]
        [Tooltip("既存のフォールバック教材文を読み込む際の論理フォルダ名。外部通信には使用しない。")]
        [SerializeField] protected string _configFolderName = "AIHintConfig";

        protected string _systemPrompt = string.Empty;
        protected bool _isRequesting;

        protected abstract string Tag { get; }

        /// <summary>
        /// 公開版では各マネージャーが持つフォールバック教材文だけを使用する。
        /// </summary>
        protected virtual void LoadSystemPrompt(string fileName, string fallbackPrompt)
        {
            _systemPrompt = fallbackPrompt ?? string.Empty;
        }

        /// <summary>
        /// ネットワーク要求の代わりに、既存画面で確認できるオフライン応答を返す。
        /// </summary>
        protected IEnumerator SendLLMRequestAsync(
            string userPrompt,
            int maxTokens,
            float temperature,
            System.Action<string> onComplete,
            System.Action<string> onError = null)
        {
            yield return null;
            onComplete?.Invoke(BuildOfflineResponse(userPrompt));
        }

        private string BuildOfflineResponse(string userPrompt)
        {
            if (Tag.Contains("Feedback"))
            {
                return "接続結果を確認しました。正解図と現在の接続図を比べ、機器の役割と接続順を振り返りましょう。";
            }

            if (!string.IsNullOrEmpty(userPrompt) && userPrompt.Contains("【演習完了】"))
            {
                return "すべての接続が正しい状態です。機器の役割と接続順をもう一度確認してみましょう。";
            }

            return "現在の接続を確認し、ONUとルーターの役割に合うポートを一つずつ見直しましょう。";
        }

        protected void SetLoadingState(GameObject indicator, bool isLoading)
        {
            if (indicator != null)
            {
                indicator.SetActive(isLoading);
            }
        }

        protected void DisplayText(TextMeshProUGUI displayText, string text, string logPrefix = "Response")
        {
            if (displayText != null)
            {
                displayText.text = text;
            }
            else
            {
                Debug.Log($"{Tag} {logPrefix}: {text}");
            }
        }

        protected bool CheckAIEnabled()
        {
            if (!AIHintManager.IsAIEnabled)
            {
                Debug.Log($"{Tag} 学習支援が無効のため処理をスキップしました。");
                return false;
            }

            return true;
        }

        protected bool IsCurrentlyRequesting()
        {
            if (_isRequesting)
            {
                Debug.Log($"{Tag} 処理中です。お待ちください。");
                return true;
            }

            return false;
        }

    }
}
