using UnityEngine;
using TryAR.PlantUML;

namespace TryAR.ExerciseManage
{
    /// <summary>
    /// 演習状態を参照する LLM 管理クラスの共通基底。
    /// Hint / Feedback / 将来の問題生成が同じ文脈構築ルートを共有できるようにする。
    /// </summary>
    public abstract class BaseExerciseLLMManager : BaseLLMManager
    {
        [Header("Dependencies")]
        [SerializeField] protected NetworkExerciseManager _exerciseManager;
        [SerializeField] protected NetworkDiagramExporter _diagramExporter;

        protected void ResolveExerciseDependencies()
        {
            _exerciseManager = SceneComponentResolver.ResolveOrFind(_exerciseManager, Tag, nameof(_exerciseManager));
            _diagramExporter = SceneComponentResolver.ResolveOrFind(_diagramExporter, Tag, nameof(_diagramExporter));
        }

        protected ExerciseAIContext BuildExerciseContext()
        {
            ResolveExerciseDependencies();
            return ExerciseAIContextBuilder.Build(_exerciseManager, _diagramExporter);
        }
    }
}
