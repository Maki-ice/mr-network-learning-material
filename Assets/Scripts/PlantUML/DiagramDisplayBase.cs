using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace TryAR.PlantUML
{
    /// <summary>
    /// Base class for components that render PlantUML diagrams into a RawImage.
    /// </summary>
    public abstract class DiagramDisplayBase : MonoBehaviour
    {
        [Header("Display")]
        [Tooltip("RawImage that receives the rendered PlantUML diagram.")]
        [SerializeField] protected RawImage _targetDisplay;

        [Tooltip("Optional size reference. If omitted, the display parent is used.")]
        [SerializeField] protected RectTransform _sizeReference;

        [Header("Rendering")]
        [Tooltip("Multiplier applied to the display size when requesting the PNG from PlantUML.")]
        [SerializeField]
        [Range(1f, 4f)]
        protected float _resolutionScale = 2.0f;

        public RawImage TargetDisplay
        {
            get => _targetDisplay;
            set => _targetDisplay = value;
        }

        public RectTransform SizeReference
        {
            get => _sizeReference;
            set => _sizeReference = value;
        }

        protected void RenderPlantUML(string plantUmlCode)
        {
            if (_targetDisplay == null)
            {
                Debug.LogError($"[{GetType().Name}] Target display is not assigned.");
                return;
            }

            if (string.IsNullOrEmpty(plantUmlCode))
            {
                Debug.LogWarning($"[{GetType().Name}] PlantUML code is empty.");
                return;
            }

            string adjustedCode = PlantUMLRenderUtility.AdjustScaleForDisplay(
                plantUmlCode,
                _targetDisplay,
                _sizeReference,
                _resolutionScale,
                $"[{GetType().Name}]");

            Debug.Log($"[{GetType().Name}] Rendering PlantUML. Preview: {adjustedCode.Substring(0, Mathf.Min(200, adjustedCode.Length))}");
            StartCoroutine(FetchAndDisplayImage(adjustedCode));
        }

        protected IEnumerator FetchAndDisplayImage(string plantUmlCode)
        {
            string encoded = PlantUMLRenderUtility.EncodePlantUML(plantUmlCode);
            string url = PlantUMLRenderUtility.PlantUMLServerUrl + encoded;

            Debug.Log($"[{GetType().Name}] Requesting PlantUML image. URL length: {url.Length}");

            using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(url))
            {
                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogError($"[{GetType().Name}] Failed to download PlantUML image: {request.error}");
                    yield break;
                }

                Texture2D texture = DownloadHandlerTexture.GetContent(request);
                _targetDisplay.texture = texture;
                FitToContainerWithAspect(texture);

                Debug.Log($"[{GetType().Name}] Diagram rendered successfully.");
            }
        }

        protected void FitToContainerWithAspect(Texture2D texture)
        {
            PlantUMLRenderUtility.FitToContainerWithAspect(
                texture,
                _targetDisplay,
                _sizeReference,
                $"[{GetType().Name}]");
        }
    }
}
