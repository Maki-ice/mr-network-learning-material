using UnityEngine;
using TryAR.Snap;

namespace TryAR.PlantUML
{
    /// <summary>
    /// 接続状態の変更を検知してリアルタイムで接続図を更新するコンポーネント。
    /// SnapZoneManager.OnConnectionChangedイベントを購読し、自動的に図を更新します。
    /// </summary>
    public class RealtimeConnectionDiagram : DiagramDisplayBase
    {
        #region Serialized Fields

        [Header("リアルタイム更新設定")]
        [Tooltip("自動更新を有効にする")]
        [SerializeField] private bool _autoRefreshEnabled = true;

        [Tooltip("初回表示を行うかどうか")]
        [SerializeField] private bool _refreshOnStart = true;

        [Tooltip("PlantUML画像ではなくUnity UIで接続図を直接描画する")]
        [SerializeField] private bool _preferUnityUiRenderer = true;

        [Tooltip("Unity UI描画に失敗した場合にPlantUML画像表示へ戻す")]
        [SerializeField] private bool _fallbackToPlantUmlImage = true;

        #endregion

        #region Cached References

        [SerializeField] private NetworkExerciseManager _exerciseManager;
        [SerializeField] private NetworkDiagramExporter _diagramExporter;

        #endregion

        #region Public Properties

        /// <summary>
        /// 自動更新の有効/無効を設定
        /// </summary>
        public bool AutoRefreshEnabled
        {
            get => _autoRefreshEnabled;
            set => _autoRefreshEnabled = value;
        }

        #endregion

        #region Unity Lifecycle

private void Start()
        {
            ResolveDependencies();

            if (_autoRefreshEnabled)
            {
                SnapZoneManager.OnConnectionChanged += OnConnectionChanged;
            }

            if (_refreshOnStart)
            {
                RefreshDiagram();
            }
        }

private void ResolveDependencies()
        {
            _exerciseManager = TryAR.ExerciseManage.SceneComponentResolver.ResolveOrFind(_exerciseManager, "[RealtimeConnectionDiagram]", nameof(_exerciseManager));
            _diagramExporter = TryAR.ExerciseManage.SceneComponentResolver.ResolveOrFind(_diagramExporter, "[RealtimeConnectionDiagram]", nameof(_diagramExporter));
        }


        private void OnDestroy()
        {
            // イベント購読解除
            SnapZoneManager.OnConnectionChanged -= OnConnectionChanged;
        }

        #endregion

        #region Event Handlers

        /// <summary>
        /// 接続状態が変化した時のイベントハンドラ
        /// </summary>
        private void OnConnectionChanged()
        {
            if (_autoRefreshEnabled)
            {
                RefreshDiagram();
                Debug.Log("[RealtimeConnectionDiagram] 接続変化を検知 - 図を自動更新しました");
            }
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// 現在の接続状態を取得して図を更新する。
        /// ボタンのOnClickイベントに直接登録可能。
        /// </summary>
public void RefreshDiagram()
        {
            ResolveDependencies();

            if (_exerciseManager == null || _diagramExporter == null)
            {
                Debug.LogWarning("[RealtimeConnectionDiagram] DiagramExporter or ExerciseManager is missing.");
                return;
            }

            var currentConnections = _exerciseManager.GetCurrentConnections();
            string plantUmlCode = _diagramExporter.GetPlantUMLCode(_exerciseManager.allDevices, currentConnections);

            if (_preferUnityUiRenderer && TryRenderWithUnityUi(plantUmlCode))
            {
                return;
            }

            RenderPlantUML(plantUmlCode);
        }

        private bool TryRenderWithUnityUi(string plantUmlCode)
        {
            if (_targetDisplay == null || string.IsNullOrWhiteSpace(plantUmlCode))
            {
                return false;
            }

            UnityConnectionDiagramRenderer renderer = _targetDisplay.GetComponent<UnityConnectionDiagramRenderer>();
            if (renderer == null)
            {
                renderer = _targetDisplay.gameObject.AddComponent<UnityConnectionDiagramRenderer>();
            }

            renderer.RenderPlantUML(plantUmlCode);

            if (!_fallbackToPlantUmlImage)
            {
                return true;
            }

            return renderer.HasRenderableContent;
        }

        /// <summary>
        /// 自動更新を有効化
        /// </summary>
        public void EnableAutoRefresh()
        {
            if (!_autoRefreshEnabled)
            {
                _autoRefreshEnabled = true;
                SnapZoneManager.OnConnectionChanged += OnConnectionChanged;
                Debug.Log("[RealtimeConnectionDiagram] 自動更新を有効化しました");
            }
        }

        /// <summary>
        /// 自動更新を無効化
        /// </summary>
        public void DisableAutoRefresh()
        {
            if (_autoRefreshEnabled)
            {
                _autoRefreshEnabled = false;
                SnapZoneManager.OnConnectionChanged -= OnConnectionChanged;
                Debug.Log("[RealtimeConnectionDiagram] 自動更新を無効化しました");
            }
        }

        #endregion
    }
}
