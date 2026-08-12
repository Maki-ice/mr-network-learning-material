using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace TryAR.PlantUML
{
    /// <summary>
    /// Renders PlantUML diagrams to the main display and optional named targets.
    /// </summary>
    public class PlantUMLRenderer : MonoBehaviour
    {
        [Header("Default Target")]
        [Tooltip("Default RawImage used when no specific target is supplied.")]
        public RawImage targetDisplay;

        [Tooltip("Optional size reference for the default target.")]
        public RectTransform targetContainer;

        [Header("Additional Targets")]
        [Tooltip("Named render targets available through RenderDiagramTo.")]
        [SerializeField] private List<RenderTarget> _additionalTargets = new List<RenderTarget>();

        [Header("Rendering")]
        [Tooltip("Multiplier applied to the display size when requesting the PNG from PlantUML.")]
        [SerializeField]
        [Range(1f, 4f)]
        private float _resolutionScale = 2.0f;

        [System.Serializable]
        public class RenderTarget
        {
            [Tooltip("Identifier used to select this target.")]
            public string id;

            [Tooltip("RawImage that receives the rendered diagram.")]
            public RawImage display;

            [Tooltip("Optional size reference. If omitted, the display parent is used.")]
            public RectTransform container;
        }

        private Dictionary<string, RenderTarget> _targetCache;

        private void Awake()
        {
            BuildTargetCache();
        }

        public void RenderDiagram(string plantUmlCode)
        {
            if (targetDisplay == null)
            {
                Debug.LogError("[PlantUMLRenderer] Default target display is not assigned.");
                return;
            }

            string adjustedCode = AdjustPlantUMLScaleForDisplay(plantUmlCode, targetDisplay, targetContainer);
            StartCoroutine(FetchPlantUMLImage(adjustedCode, 0f, targetDisplay, targetContainer));
        }

        public void RenderDiagramWithTiming(string plantUmlCode, float codeGenerationTime)
        {
            if (targetDisplay == null)
            {
                Debug.LogError("[PlantUMLRenderer] Default target display is not assigned.");
                return;
            }

            string adjustedCode = AdjustPlantUMLScaleForDisplay(plantUmlCode, targetDisplay, targetContainer);
            StartCoroutine(FetchPlantUMLImage(adjustedCode, codeGenerationTime, targetDisplay, targetContainer));
        }

        public void RenderDiagramTo(string plantUmlCode, string targetId)
        {
            RenderTarget target = GetTargetById(targetId);
            if (target == null || target.display == null)
            {
                Debug.LogError($"[PlantUMLRenderer] Render target '{targetId}' was not found or is missing a RawImage.");
                return;
            }

            string adjustedCode = AdjustPlantUMLScaleForDisplay(plantUmlCode, target.display, target.container);
            StartCoroutine(FetchPlantUMLImage(adjustedCode, 0f, target.display, target.container));
        }

        public void RenderDiagramToWithTiming(string plantUmlCode, string targetId, float codeGenerationTime)
        {
            RenderTarget target = GetTargetById(targetId);
            if (target == null || target.display == null)
            {
                Debug.LogError($"[PlantUMLRenderer] Render target '{targetId}' was not found or is missing a RawImage.");
                return;
            }

            string adjustedCode = AdjustPlantUMLScaleForDisplay(plantUmlCode, target.display, target.container);
            StartCoroutine(FetchPlantUMLImage(adjustedCode, codeGenerationTime, target.display, target.container));
        }

        public void RenderDiagramToDisplay(string plantUmlCode, RawImage display, RectTransform container = null)
        {
            if (display == null)
            {
                Debug.LogError("[PlantUMLRenderer] Display is null.");
                return;
            }

            string adjustedCode = AdjustPlantUMLScaleForDisplay(plantUmlCode, display, container);
            StartCoroutine(FetchPlantUMLImage(adjustedCode, 0f, display, container));
        }

        public void AddRenderTarget(string id, RawImage display, RectTransform container = null)
        {
            if (string.IsNullOrEmpty(id))
            {
                Debug.LogWarning("[PlantUMLRenderer] Target id is empty.");
                return;
            }

            var target = new RenderTarget
            {
                id = id,
                display = display,
                container = container
            };

            _additionalTargets.Add(target);
            if (_targetCache == null)
            {
                _targetCache = new Dictionary<string, RenderTarget>();
            }
            _targetCache[id] = target;
        }

        public void RemoveRenderTarget(string id)
        {
            _additionalTargets.RemoveAll(target => target.id == id);
            _targetCache?.Remove(id);
        }

        public bool HasRenderTarget(string id)
        {
            return GetTargetById(id) != null;
        }

        private void BuildTargetCache()
        {
            _targetCache = new Dictionary<string, RenderTarget>();
            foreach (RenderTarget target in _additionalTargets)
            {
                if (!string.IsNullOrEmpty(target.id))
                {
                    _targetCache[target.id] = target;
                }
            }
        }

        private RenderTarget GetTargetById(string id)
        {
            if (_targetCache == null)
            {
                BuildTargetCache();
            }

            _targetCache.TryGetValue(id, out RenderTarget target);
            return target;
        }

        private string AdjustPlantUMLScaleForDisplay(string plantUmlCode, RawImage display, RectTransform container)
        {
            return PlantUMLRenderUtility.AdjustScaleForDisplay(
                plantUmlCode,
                display,
                container,
                _resolutionScale,
                "[PlantUMLRenderer]");
        }

        private IEnumerator FetchPlantUMLImage(string code, float codeGenerationTime, RawImage display, RectTransform container)
        {
            float renderStartTime = Time.realtimeSinceStartup;

            string encoded = PlantUMLRenderUtility.EncodePlantUML(code);
            string url = PlantUMLRenderUtility.PlantUMLServerUrl + encoded;

            Debug.Log($"[PlantUMLRenderer] Requesting diagram. URL length: {url.Length}");

            using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(url))
            {
                yield return request.SendWebRequest();

                float renderTime = Time.realtimeSinceStartup - renderStartTime;

                if (request.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogError($"[PlantUMLRenderer] Failed to download diagram: {request.error}");
                    yield break;
                }

                Texture2D texture = DownloadHandlerTexture.GetContent(request);
                display.texture = texture;
                PlantUMLRenderUtility.FitToContainerWithAspect(texture, display, container, "[PlantUMLRenderer]");

                Debug.Log($"[PlantUMLRenderer] Diagram rendered successfully. Image render: {renderTime:F3}s");

                if (display == targetDisplay && TryAR.ExerciseManage.ExerciseLogger.Instance != null)
                {
                    TryAR.ExerciseManage.ExerciseLogger.Instance.LogDiagramGeneration(codeGenerationTime, renderTime);
                }
            }
        }
    }
}
