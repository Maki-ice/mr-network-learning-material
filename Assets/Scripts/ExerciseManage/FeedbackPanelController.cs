using UnityEngine;
using UnityEngine.UI;

namespace TryAR.ExerciseManage
{
    /// <summary>
    /// FeedBackPanelの制御を行うコントローラー。
    /// FinishButtonが押された時にStartSceneに戻る機能を提供。
    /// </summary>
    public class FeedbackPanelController : MonoBehaviour
    {
        [Header("ボタン参照")]
        [SerializeField] private Button _finishButton;
        
        [Tooltip("EndButtonの検索名（自動検出用）")]
        [SerializeField] private string _finishButtonName = "EndButton";
        
        private void OnEnable()
        {
            // FinishButtonが設定されていない場合は自動検出
            if (_finishButton == null)
            {
                _finishButton = FindButtonByName(_finishButtonName);
            }
            
            // ボタンにリスナーを登録（重複登録を防ぐため一度解除してから登録）
            if (_finishButton != null)
            {
                _finishButton.onClick.RemoveListener(OnFinishButtonClicked);
                _finishButton.onClick.AddListener(OnFinishButtonClicked);
                Debug.Log($"[FeedbackPanelController] FinishButton登録完了: {_finishButton.name}");
            }
            else
            {
                Debug.LogWarning($"[FeedbackPanelController] FinishButton '{_finishButtonName}' が見つかりません");
            }
        }
        
        private void OnDisable()
        {
            if (_finishButton != null)
            {
                _finishButton.onClick.RemoveListener(OnFinishButtonClicked);
            }
        }
        
        /// <summary>
        /// FinishButtonクリック時の処理 - StartSceneに遷移
        /// </summary>
        public void OnFinishButtonClicked()
        {
            Debug.Log("[FeedbackPanelController] FinishButton pressed - returning to StartScene");
            
            if (GameSceneManager.Instance != null)
            {
                GameSceneManager.Instance.LoadStartScene();
            }
            else
            {
                Debug.LogError("[FeedbackPanelController] GameSceneManager.Instance is null!");
            }
        }
        
        /// <summary>
        /// StartSceneに戻る（ボタンのOnClickイベントから直接呼び出し可能）
        /// </summary>
        public void ReturnToStartScene()
        {
            OnFinishButtonClicked();
        }
        
        /// <summary>
        /// 子要素からボタンを名前で検索
        /// </summary>
        private Button FindButtonByName(string buttonName)
        {
            Transform found = FindChildByNameRecursive(transform, buttonName);
            if (found != null)
            {
                return found.GetComponent<Button>();
            }
            return null;
        }
        
        /// <summary>
        /// 再帰的に子要素を名前で検索
        /// </summary>
        private Transform FindChildByNameRecursive(Transform parent, string name)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child.name == name)
                    return child;
                    
                Transform result = FindChildByNameRecursive(child, name);
                if (result != null)
                    return result;
            }
            return null;
        }
    }
}
