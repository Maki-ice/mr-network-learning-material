using System.Collections;
using TMPro;
using TryAR.PlantUML;
using UnityEngine;
using UnityEngine.UI;

namespace TryAR.ExerciseManage
{
    public class ExerciseFeedbackFlowController : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private UIPanelVisibilityController _exercisePanel;
        [SerializeField] private UIPanelVisibilityController _feedbackPanel;

        [Header("Feedback")]
        [SerializeField] private AIFeedbackManager _feedbackManager;
        [SerializeField] private TextMeshProUGUI _feedbackStatusText;
        [SerializeField] private string _loadingMessage = "フィードバックを生成中...";

        [Header("Diagrams")]
        [SerializeField] private ManualConnectionDiagram _playerConnectionDiagram;
        [SerializeField] private AnswerKeyDiagram _answerKeyDiagram;
        [SerializeField] private RawImage _playerDiagramDisplay;
        [SerializeField] private RawImage _correctDiagramDisplay;
        [SerializeField] private NetworkDiagramExporter _diagramExporter;
        [SerializeField] private NetworkExerciseManager _exerciseManager;
        [SerializeField] private string _playerDiagramPanelName = "PlayerConnectionPanel";
        [SerializeField] private string _correctDiagramPanelName = "CorrectConnectionPanel";
        [SerializeField] private string _diagramDisplayName = "DiagramDisplay";

        private void Awake()
        {
            ResolveReferences();
        }

        public void OpenFeedbackPanel()
        {
            ResolveReferences();

            if (_feedbackPanel != null)
            {
                _feedbackPanel.Show();
            }

            if (_feedbackStatusText != null)
            {
                _feedbackStatusText.text = _loadingMessage;
            }

            if (ExerciseLogger.Instance != null)
            {
                ExerciseLogger.Instance.EnsureSessionExists();
            }

            if (_feedbackManager != null)
            {
                _feedbackManager.RequestFeedback();
            }
            else
            {
                string message = "エラー: フィードバック生成機能が見つかりません。";
                if (_feedbackStatusText != null)
                {
                    _feedbackStatusText.text = message;
                }

                var logger = ExerciseLogger.Instance;
                if (logger != null && logger.CurrentSession != null && logger.IsSessionActive)
                {
                    bool shouldEndSession = logger.CurrentSession.isCompleted;
                    logger.LogFeedback("", message);
                    if (shouldEndSession)
                    {
                        logger.EndSession(true);
                    }
                }

                Debug.LogWarning("[ExerciseFeedbackFlowController] AIFeedbackManager is not assigned.");
            }

            StartDiagramRenderingCoroutine();

            if (_exercisePanel != null)
            {
                _exercisePanel.Hide();
            }
        }

        private void StartDiagramRenderingCoroutine()
        {
            if (_feedbackPanel != null && _feedbackPanel.isActiveAndEnabled)
            {
                _feedbackPanel.StartCoroutine(RenderDiagramsAfterLayout());
                return;
            }

            StartCoroutine(RenderDiagramsAfterLayout());
        }

        private IEnumerator RenderDiagramsAfterLayout()
        {
            yield return null;
            yield return null;

            RenderPlayerConnectionDiagram();
            RenderCorrectConnectionDiagram();
        }

        private void RenderPlayerConnectionDiagram()
        {
            ResolveReferences();

            if (_playerDiagramDisplay != null && _diagramExporter != null && _exerciseManager != null)
            {
                var currentConnections = _exerciseManager.GetCurrentConnections();
                string plantUmlCode = _diagramExporter.GetPlantUMLCode(_exerciseManager.allDevices, currentConnections);
                if (TryRenderFeedbackDiagramWithUnityUI(_playerDiagramDisplay, plantUmlCode, "player"))
                {
                    return;
                }
            }

            if (_playerConnectionDiagram != null)
            {
                _playerConnectionDiagram.RefreshDiagram();
            }
        }

        private void RenderCorrectConnectionDiagram()
        {
            ResolveReferences();

            if (_correctDiagramDisplay != null && _diagramExporter != null && _exerciseManager != null)
            {
                string plantUmlCode = _diagramExporter.GetAnswerKeyPlantUMLCode(_exerciseManager.answerKey);
                if (TryRenderFeedbackDiagramWithUnityUI(_correctDiagramDisplay, plantUmlCode, "correct"))
                {
                    return;
                }
            }

            if (_answerKeyDiagram != null)
            {
                _answerKeyDiagram.ShowAnswerKey();
            }
        }

        private bool TryRenderFeedbackDiagramWithUnityUI(RawImage display, string plantUmlCode, string diagramName)
        {
            if (display == null || string.IsNullOrWhiteSpace(plantUmlCode))
            {
                return false;
            }

            UnityConnectionDiagramRenderer unityRenderer = display.GetComponent<UnityConnectionDiagramRenderer>();
            if (unityRenderer == null)
            {
                unityRenderer = display.gameObject.AddComponent<UnityConnectionDiagramRenderer>();
            }

            unityRenderer.RenderPlantUML(plantUmlCode);
            Debug.Log($"[ExerciseFeedbackFlowController] Rendered {diagramName} feedback diagram with Unity UI.");
            return unityRenderer.HasRenderableContent;
        }

        private void ResolveReferences()
        {
            if (_exercisePanel == null)
            {
                _exercisePanel = GetComponent<UIPanelVisibilityController>();
            }

            if (_feedbackPanel == null)
            {
                GameObject feedbackObject = FindInactiveSceneObjectByName("FeedBackPanel");
                if (feedbackObject != null)
                {
                    _feedbackPanel = feedbackObject.GetComponent<UIPanelVisibilityController>();
                    if (_feedbackPanel == null)
                    {
                        _feedbackPanel = feedbackObject.AddComponent<UIPanelVisibilityController>();
                    }
                }
            }

            GameObject feedbackRoot = _feedbackPanel != null ? _feedbackPanel.gameObject : null;

            if (_feedbackManager == null)
            {
                _feedbackManager = feedbackRoot != null
                    ? feedbackRoot.GetComponentInChildren<AIFeedbackManager>(true)
                    : FindFirstObjectByType<AIFeedbackManager>();
            }

            if (_feedbackStatusText == null && feedbackRoot != null)
            {
                _feedbackStatusText = FindTextByName(feedbackRoot.transform, "FeedbackText");
            }

            if (_playerConnectionDiagram == null && feedbackRoot != null)
            {
                _playerConnectionDiagram = feedbackRoot.GetComponentInChildren<ManualConnectionDiagram>(true);
            }

            if (_answerKeyDiagram == null && feedbackRoot != null)
            {
                _answerKeyDiagram = feedbackRoot.GetComponentInChildren<AnswerKeyDiagram>(true);
            }

            if (_playerConnectionDiagram == null)
            {
                Transform playerPanel = FindSceneObjectByName(_playerDiagramPanelName)?.transform;
                _playerConnectionDiagram = playerPanel != null
                    ? playerPanel.GetComponentInChildren<ManualConnectionDiagram>(true)
                    : null;
            }

            if (_answerKeyDiagram == null)
            {
                Transform correctPanel = FindSceneObjectByName(_correctDiagramPanelName)?.transform;
                _answerKeyDiagram = correctPanel != null
                    ? correctPanel.GetComponentInChildren<AnswerKeyDiagram>(true)
                    : null;
            }

            if (_playerDiagramDisplay == null)
            {
                _playerDiagramDisplay = FindDiagramDisplay(_playerDiagramPanelName);
            }

            if (_correctDiagramDisplay == null)
            {
                _correctDiagramDisplay = FindDiagramDisplay(_correctDiagramPanelName);
            }

            _diagramExporter = SceneComponentResolver.ResolveOrFind(_diagramExporter, "[ExerciseFeedbackFlowController]", nameof(_diagramExporter));
            _exerciseManager = SceneComponentResolver.ResolveOrFind(_exerciseManager, "[ExerciseFeedbackFlowController]", nameof(_exerciseManager));
        }

        private RawImage FindDiagramDisplay(string panelName)
        {
            GameObject panelObject = FindSceneObjectByName(panelName);
            if (panelObject == null)
            {
                return null;
            }

            Transform namedDisplay = FindChildByName(panelObject.transform, _diagramDisplayName);
            if (namedDisplay != null && namedDisplay.TryGetComponent(out RawImage namedRawImage))
            {
                return namedRawImage;
            }

            return panelObject.GetComponentInChildren<RawImage>(true);
        }

        private Transform FindChildByName(Transform parent, string objectName)
        {
            if (parent == null)
            {
                return null;
            }

            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child.name == objectName)
                {
                    return child;
                }
            }

            for (int i = 0; i < parent.childCount; i++)
            {
                Transform result = FindChildByName(parent.GetChild(i), objectName);
                if (result != null)
                {
                    return result;
                }
            }

            return null;
        }

        private TextMeshProUGUI FindTextByName(Transform parent, string objectName)
        {
            if (parent == null)
            {
                return null;
            }

            TextMeshProUGUI[] texts = parent.GetComponentsInChildren<TextMeshProUGUI>(true);
            foreach (TextMeshProUGUI text in texts)
            {
                if (text != null && text.gameObject.name == objectName)
                {
                    return text;
                }
            }

            return null;
        }

        private GameObject FindInactiveSceneObjectByName(string objectName)
        {
            foreach (GameObject candidate in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (candidate.scene.isLoaded && candidate.name == objectName)
                {
                    return candidate;
                }
            }

            return null;
        }

        private GameObject FindSceneObjectByName(string objectName)
        {
            return FindInactiveSceneObjectByName(objectName);
        }
    }
}
