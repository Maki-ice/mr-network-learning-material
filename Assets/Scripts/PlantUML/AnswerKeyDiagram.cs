using UnityEngine;

namespace TryAR.PlantUML
{
    /// <summary>
    /// 正解の接続構成を表示するコンポーネント。
    /// NetworkExerciseManager.answerKeyから図を生成して表示します。
    /// </summary>
    public class AnswerKeyDiagram : DiagramDisplayBase
    {
        #region Serialized Fields

        [Header("表示設定")]
        [Tooltip("コンポーネント開始時に自動的に正解図を表示する")]
        [SerializeField] private bool _showOnStart = false;

        #endregion

        #region Cached References

        [SerializeField] private NetworkExerciseManager _exerciseManager;
        [SerializeField] private NetworkDiagramExporter _diagramExporter;

        #endregion

        #region Unity Lifecycle

private void Start()
        {
            ResolveDependencies();

            if (_showOnStart)
            {
                ShowAnswerKey();
            }
        }

private void ResolveDependencies()
        {
            _exerciseManager = TryAR.ExerciseManage.SceneComponentResolver.ResolveOrFind(_exerciseManager, "[AnswerKeyDiagram]", nameof(_exerciseManager));
            _diagramExporter = TryAR.ExerciseManage.SceneComponentResolver.ResolveOrFind(_diagramExporter, "[AnswerKeyDiagram]", nameof(_diagramExporter));
        }


        #endregion

        #region Public Methods

        /// <summary>
        /// 正解の接続図を表示する。
        /// ボタンのOnClickイベントに直接登録可能。
        /// </summary>
public void ShowAnswerKey()
        {
            ResolveDependencies();

            if (_exerciseManager == null || _diagramExporter == null)
            {
                Debug.LogWarning("[AnswerKeyDiagram] DiagramExporter or ExerciseManager is missing.");
                return;
            }

            if (_exerciseManager.answerKey == null || _exerciseManager.answerKey.Count == 0)
            {
                Debug.LogWarning("[AnswerKeyDiagram] Answer key is not configured.");
                return;
            }

            string plantUmlCode = _diagramExporter.GetAnswerKeyPlantUMLCode(_exerciseManager.answerKey);

            Debug.Log("[AnswerKeyDiagram] Rendering answer key diagram.");
            RenderPlantUML(plantUmlCode);
        }

        #endregion
    }
}
