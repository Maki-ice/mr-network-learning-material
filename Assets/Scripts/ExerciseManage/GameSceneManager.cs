using UnityEngine;
using UnityEngine.SceneManagement;

namespace TryAR.ExerciseManage
{
    /// <summary>
    /// 演習シーンの選択肢
    /// </summary>
    public enum ExerciseSceneType
    {
        ExerciseScene1,
        ExerciseScene2,
        ExerciseScene4
    }

    public enum MarkerSet
    {
        SetA,
        SetB
    }

    /// <summary>
    /// シーン遷移を一元管理するシングルトンクラス。
    /// DontDestroyOnLoadでシーン間を跨いで存在し続ける。
    /// </summary>
    public class GameSceneManager : MonoBehaviour
    {
        #region Singleton
        private static GameSceneManager _instance;
        private static MarkerSet _effectiveMarkerSet = MarkerSet.SetA;
        public static GameSceneManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    Debug.LogWarning("[GameSceneManager] Instance is null. Make sure GameSceneManager exists in the scene.");
                }
                return _instance;
            }
        }
        #endregion

        #region Scene Names
        // シーン名を定数で管理（Build Settingsに登録されている名前と一致させる）
        public const string SCENE_START = "StartScene";
        public const string SCENE_TUTORIAL = "TutorialScene";
        public const string SCENE_RECORDING = "RecordingScene";
        public const string SCENE_NW_STUDY = "NWStudyScene";

        [Header("演習シーン設定")]
        [Tooltip("使用する演習シーンを選択")]
        [SerializeField] private ExerciseSceneType _exerciseSceneType = ExerciseSceneType.ExerciseScene4;

        /// <summary>
        /// 選択された演習シーン名を取得
        /// </summary>
        public string ExerciseSceneName => _exerciseSceneType.ToString();
        #endregion

        #region Properties
        /// <summary>
        /// 現在選択されているシナリオID
        /// </summary>
        public int CurrentScenarioId { get; private set; } = -1;

        /// <summary>
        /// 現在選択されているシナリオデータ
        /// </summary>
        public ScenarioData CurrentScenario { get; private set; }

        /// <summary>
        /// 現在のシーン名
        /// </summary>
        public string CurrentSceneName => SceneManager.GetActiveScene().name;

        public MarkerSet SelectedMarkerSet { get; private set; } = MarkerSet.SetA;

        public static MarkerSet EffectiveMarkerSet => _effectiveMarkerSet;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            // シングルトンパターン
            if (_instance == null)
            {
                _instance = this;
                _effectiveMarkerSet = MarkerSet.SetA;
                DontDestroyOnLoad(gameObject);
                Debug.Log("[GameSceneManager] Initialized.");
            }
            else if (_instance != this)
            {
                Debug.Log("[GameSceneManager] Duplicate instance destroyed.");
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (_instance != this)
            {
                return;
            }

            _instance = null;
            _effectiveMarkerSet = MarkerSet.SetA;
        }
        #endregion

        #region Scene Navigation Methods
        /// <summary>
        /// スタートシーンへ遷移
        /// </summary>
        public void LoadStartScene()
        {
            Debug.Log("[GameSceneManager] Loading StartScene...");
            ClearScenarioSelection();
            SceneManager.LoadScene(SCENE_START);
        }

        /// <summary>
        /// NW機器学習シーンへ遷移
        /// </summary>
        public void LoadNWStudyScene()
        {
            Debug.Log("[GameSceneManager] Loading NWStudyScene...");
            SceneManager.LoadScene(SCENE_NW_STUDY);
        }

        public void SelectMarkerSet(MarkerSet markerSet)
        {
            SelectedMarkerSet = markerSet;
            _effectiveMarkerSet = markerSet;
            Debug.Log($"[GameSceneManager] Marker set selected: {markerSet}");
        }

        public static bool IsMarkerIdInSet(int markerId, MarkerSet markerSet)
        {
            return markerSet == MarkerSet.SetA
                ? markerId >= 0 && markerId <= 3
                : markerId >= 10 && markerId <= 13;
        }

        /// <summary>
        /// Stores the selected scenario and opens the pre-exercise tutorial scene.
        /// </summary>
        public void LoadTutorialScene(int scenarioId)
        {
            CurrentScenarioId = scenarioId;
            Debug.Log($"[GameSceneManager] Loading TutorialScene with Scenario ID: {scenarioId}");
            SceneManager.LoadScene(SCENE_TUTORIAL);
        }

        /// <summary>
        /// Stores the selected scenario and opens the pre-exercise tutorial scene.
        /// </summary>
        public void LoadTutorialScene(ScenarioData scenario)
        {
            if (scenario == null)
            {
                Debug.LogError("[GameSceneManager] ScenarioData is null!");
                return;
            }

            CurrentScenario = scenario;
            CurrentScenarioId = scenario.ScenarioId;
            Debug.Log($"[GameSceneManager] Loading TutorialScene with Scenario: {scenario.ScenarioName}");
            SceneManager.LoadScene(SCENE_TUTORIAL);
        }

        /// <summary>
        /// Opens the hand-guide recording utility scene.
        /// </summary>
        public void LoadRecordingScene()
        {
            Debug.Log("[GameSceneManager] Loading RecordingScene...");
            SceneManager.LoadScene(SCENE_RECORDING);
        }

        /// <summary>
        /// 演習シーンへ遷移（シナリオIDを指定）
        /// </summary>
        /// <param name="scenarioId">選択されたシナリオのID</param>
        public void LoadExerciseScene(int scenarioId)
        {
            CurrentScenarioId = scenarioId;
            Debug.Log($"[GameSceneManager] Loading {ExerciseSceneName} with Scenario ID: {scenarioId}");
            SceneManager.LoadScene(ExerciseSceneName);
        }

        /// <summary>
        /// 演習シーンへ遷移（ScenarioDataを指定）
        /// </summary>
        /// <param name="scenario">選択されたシナリオデータ</param>
        public void LoadExerciseScene(ScenarioData scenario)
        {
            if (scenario == null)
            {
                Debug.LogError("[GameSceneManager] ScenarioData is null!");
                return;
            }

            CurrentScenario = scenario;
            CurrentScenarioId = scenario.ScenarioId;
            Debug.Log($"[GameSceneManager] Loading {ExerciseSceneName} with Scenario: {scenario.ScenarioName}");
            SceneManager.LoadScene(ExerciseSceneName);
        }

        /// <summary>
        /// Loads the currently selected exercise scene after the tutorial finishes.
        /// </summary>
        public void LoadSelectedExerciseScene()
        {
            if (CurrentScenario != null)
            {
                LoadExerciseScene(CurrentScenario);
                return;
            }

            if (CurrentScenarioId >= 0)
            {
                LoadExerciseScene(CurrentScenarioId);
                return;
            }

            Debug.Log($"[GameSceneManager] Loading {ExerciseSceneName} without a selected scenario.");
            SceneManager.LoadScene(ExerciseSceneName);
        }

        /// <summary>
        /// 現在のシーンをリロード
        /// </summary>
        public void ReloadCurrentScene()
        {
            Debug.Log($"[GameSceneManager] Reloading current scene: {CurrentSceneName}");
            SceneManager.LoadScene(CurrentSceneName);
        }

        /// <summary>
        /// シナリオ選択をクリア
        /// </summary>
        public void ClearScenarioSelection()
        {
            CurrentScenarioId = -1;
            CurrentScenario = null;
        }
        #endregion

        #region Utility Methods
        /// <summary>
        /// 指定したシーンがBuild Settingsに存在するかチェック
        /// </summary>
        public bool IsSceneInBuildSettings(string sceneName)
        {
            int sceneCount = SceneManager.sceneCountInBuildSettings;
            for (int i = 0; i < sceneCount; i++)
            {
                string path = SceneUtility.GetScenePathByBuildIndex(i);
                string name = System.IO.Path.GetFileNameWithoutExtension(path);
                if (name == sceneName)
                {
                    return true;
                }
            }
            return false;
        }
        #endregion
    }
}
