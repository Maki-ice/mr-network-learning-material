using UnityEngine;

namespace TryAR.PlantUML
{
    /// <summary>
    /// ボタン押下時に現在の接続状態を取得して表示するコンポーネント。
    /// UnityのButtonのOnClickイベントにRefreshDiagram()を登録して使用します。
    /// </summary>
    public class ManualConnectionDiagram : DiagramDisplayBase
    {
        #region Cached References

        [SerializeField] private NetworkExerciseManager _exerciseManager;
        [SerializeField] private NetworkDiagramExporter _diagramExporter;

        #endregion

        #region Unity Lifecycle

private void Start()
        {
            ResolveDependencies();
        }

private void ResolveDependencies()
        {
            _exerciseManager = TryAR.ExerciseManage.SceneComponentResolver.ResolveOrFind(_exerciseManager, "[ManualConnectionDiagram]", nameof(_exerciseManager));
            _diagramExporter = TryAR.ExerciseManage.SceneComponentResolver.ResolveOrFind(_diagramExporter, "[ManualConnectionDiagram]", nameof(_diagramExporter));
        }


        #endregion

        #region Public Methods

        /// <summary>
        /// 現在の接続状態を取得して図を表示する。
        /// ボタンのOnClickイベントに直接登録可能。
        /// </summary>
public void RefreshDiagram()
        {
            ResolveDependencies();

            if (_exerciseManager == null || _diagramExporter == null)
            {
                Debug.LogWarning("[ManualConnectionDiagram] DiagramExporter or ExerciseManager is missing.");
                return;
            }

            var currentConnections = _exerciseManager.GetCurrentConnections();
            string plantUmlCode = _diagramExporter.GetPlantUMLCode(_exerciseManager.allDevices, currentConnections);

            Debug.Log("[ManualConnectionDiagram] Rendering current connection diagram.");
            RenderPlantUML(plantUmlCode);
        }

        #endregion
    }
}
