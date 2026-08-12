using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace TryAR.PlantUML
{
    /// <summary>
    /// PlantUML rendering helpers shared by runtime display components.
    /// </summary>
    internal static class PlantUMLRenderUtility
    {
        internal const string PlantUMLServerUrl = "https://www.plantuml.com/plantuml/png/";
        private const string PlantUMLAlphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz-_";

        internal static RectTransform ResolveContainerRectTransform(RawImage display, RectTransform container, string logTag)
        {
            if (display == null) return container;

            RectTransform displayRect = display.rectTransform;
            RectTransform resolved = container;

            if (resolved == displayRect || resolved == null)
            {
                RectTransform parent = displayRect.parent as RectTransform;
                if (parent != null)
                {
                    if (resolved == displayRect)
                    {
                        Debug.LogWarning($"{logTag} size reference points to the display itself. Using the parent RectTransform instead to avoid cumulative shrinking.");
                    }

                    resolved = parent;
                }
                else if (resolved == null)
                {
                    resolved = displayRect;
                }
            }

            return resolved;
        }

        internal static bool IsLayoutControlled(RectTransform rectTransform)
        {
            if (rectTransform == null) return false;

            Transform parent = rectTransform.parent;
            if (parent == null) return false;

            return parent.GetComponent<LayoutGroup>() != null;
        }

        internal static string AdjustScaleForDisplay(string plantUmlCode, RawImage display, RectTransform container, float resolutionScale, string logTag)
        {
            RectTransform containerRect = ResolveContainerRectTransform(display, container, logTag);
            if (containerRect == null)
            {
                return plantUmlCode;
            }

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(containerRect);

            float width = containerRect.rect.width;
            float height = containerRect.rect.height;

            if (width <= 0 || height <= 0)
            {
                Debug.LogWarning($"{logTag} container size is invalid ({width} x {height}). Falling back to 600 x 400.");
                width = 600;
                height = 400;
            }

            int targetWidth = Mathf.RoundToInt(width * resolutionScale);
            int targetHeight = Mathf.RoundToInt(height * resolutionScale);

            string result = Regex.Replace(
                plantUmlCode,
                @"scale\s+(max\s+)?\d+[x*]\d+\s*\r?\n?",
                "");

            string scaleDirective = $"scale max {targetWidth}x{targetHeight}";
            result = Regex.Replace(
                result,
                @"(@startuml\s*\r?\n)",
                $"$1{scaleDirective}\n");

            Debug.Log($"{logTag} target PNG size: {targetWidth} x {targetHeight} (display {width} x {height}, scale {resolutionScale}x)");
            return result;
        }

        internal static void FitToContainerWithAspect(Texture2D texture, RawImage display, RectTransform container, string logTag)
        {
            if (texture == null || display == null) return;

            const float FitPaddingRatio = 0.88f;
            RectTransform displayRect = display.rectTransform;
            RectTransform containerRect = ResolveContainerRectTransform(display, container, logTag);
            if (containerRect == null)
            {
                Debug.LogWarning($"{logTag} container was not found.");
                return;
            }

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(containerRect);

            float containerWidth = containerRect.rect.width;
            float containerHeight = containerRect.rect.height;

            if (containerWidth <= 0 || containerHeight <= 0)
            {
                displayRect.anchorMin = Vector2.zero;
                displayRect.anchorMax = Vector2.one;
                displayRect.offsetMin = Vector2.zero;
                displayRect.offsetMax = Vector2.zero;
                return;
            }

            float textureAspect = (float)texture.width / texture.height;
            float containerAspect = containerWidth / containerHeight;

            float newWidth;
            float newHeight;

            if (textureAspect > containerAspect)
            {
                newWidth = containerWidth * FitPaddingRatio;
                newHeight = newWidth / textureAspect;
            }
            else
            {
                newHeight = containerHeight * FitPaddingRatio;
                newWidth = newHeight * textureAspect;
            }

            displayRect.pivot = new Vector2(0.5f, 0.5f);
            displayRect.anchorMin = new Vector2(0.5f, 0.5f);
            displayRect.anchorMax = new Vector2(0.5f, 0.5f);
            displayRect.anchoredPosition = Vector2.zero;
            displayRect.sizeDelta = new Vector2(newWidth, newHeight);

            Debug.Log($"{logTag} fitted image size: {newWidth} x {newHeight} inside {containerWidth} x {containerHeight}.");
        }

        internal static string EncodePlantUML(string text)
        {
            byte[] data = Encoding.UTF8.GetBytes(text);
            byte[] compressed = DeflateCompress(data);
            return Encode64(compressed);
        }

        private static byte[] DeflateCompress(byte[] data)
        {
            using (var output = new MemoryStream())
            {
                using (var deflate = new DeflateStream(output, global::System.IO.Compression.CompressionLevel.Optimal, leaveOpen: true))
                {
                    deflate.Write(data, 0, data.Length);
                }

                return output.ToArray();
            }
        }

        private static string Encode64(byte[] data)
        {
            StringBuilder builder = new StringBuilder();
            int length = data.Length;

            for (int i = 0; i < length; i += 3)
            {
                if (i + 2 < length)
                {
                    Append3Bytes(builder, data[i], data[i + 1], data[i + 2]);
                }
                else if (i + 1 < length)
                {
                    Append3Bytes(builder, data[i], data[i + 1], 0);
                }
                else
                {
                    Append3Bytes(builder, data[i], 0, 0);
                }
            }

            return builder.ToString();
        }

        private static void Append3Bytes(StringBuilder builder, byte b1, byte b2, byte b3)
        {
            int c1 = b1 >> 2;
            int c2 = ((b1 & 0x3) << 4) | (b2 >> 4);
            int c3 = ((b2 & 0xF) << 2) | (b3 >> 6);
            int c4 = b3 & 0x3F;

            builder.Append(PlantUMLAlphabet[c1 & 0x3F]);
            builder.Append(PlantUMLAlphabet[c2 & 0x3F]);
            builder.Append(PlantUMLAlphabet[c3 & 0x3F]);
            builder.Append(PlantUMLAlphabet[c4 & 0x3F]);
        }
    }
}
