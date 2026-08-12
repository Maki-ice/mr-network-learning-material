using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Oculus.Interaction;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TryAR.EditorTools
{
    public static class AllSceneUIPanelMetaNormalizer
    {
        private const string ReportPath = "docs/diagnostics/ui_panels/meta-ui-panel-audit-latest.md";
        private const string BackplatePrefabPath = "Assets/UISet/Prefabs/Backplate/EmptyUIBackplateWithCanvas.prefab";
        private const float MinimumButtonWidth = 96f;
        private const float MinimumButtonHeight = 40f;
        private const float RecommendedCanvasScale = 0.001f;
        private static readonly string[] SceneSearchFolders = { "Assets/Scenes" };

        [MenuItem("Tools/TryAR/UI/Normalize All Scene UI Panels")]
        public static void NormalizeAllSceneUIPanels()
        {
            ProcessScenes(applyFixes: true);
        }

        [MenuItem("Tools/TryAR/UI/Audit All Scene UI Panels")]
        public static void AuditAllSceneUIPanels()
        {
            ProcessScenes(applyFixes: false);
        }

        private static void ProcessScenes(bool applyFixes)
        {
            string originalScenePath = SceneManager.GetActiveScene().path;
            string[] scenePaths = FindScenePaths();
            List<SceneAuditResult> results = new List<SceneAuditResult>();

            foreach (string scenePath in scenePaths)
            {
                Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                SceneAuditResult result = AuditLoadedScene(scene, applyFixes);
                results.Add(result);

                if (applyFixes && result.Modified)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
            }

            WriteReport(results, applyFixes);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (!string.IsNullOrEmpty(originalScenePath) && File.Exists(originalScenePath))
            {
                EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);
            }

            string mode = applyFixes ? "normalized" : "audited";
            Debug.Log($"[AllSceneUIPanelMetaNormalizer] {mode} {results.Count} scene(s). Report: {ReportPath}");
        }

        private static string[] FindScenePaths()
        {
            return AssetDatabase.FindAssets("t:Scene", SceneSearchFolders)
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
                .Distinct()
                .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        private static SceneAuditResult AuditLoadedScene(Scene scene, bool applyFixes)
        {
            SceneAuditResult result = new SceneAuditResult(scene.path);
            if (!scene.isLoaded)
            {
                result.AddError("Scene could not be loaded.");
                return result;
            }

            Canvas[] canvases = FindSceneComponents<Canvas>(scene);
            result.CanvasCount = canvases.Length;

            bool hasWorldSpaceCanvas = canvases.Any(canvas => canvas.renderMode == RenderMode.WorldSpace);
            if (hasWorldSpaceCanvas)
            {
                EnsureMetaEventSystem(scene, result, applyFixes);
            }

            foreach (Canvas canvas in canvases)
            {
                AuditCanvas(canvas, result, applyFixes);
            }

            RepairTmpText(scene, result, applyFixes);
            AuditButtons(scene, result, applyFixes);
            AuditButtonOverlap(canvases, result);

            return result;
        }

        private static void EnsureMetaEventSystem(Scene scene, SceneAuditResult result, bool applyFixes)
        {
            EventSystem eventSystem = FindSceneComponents<EventSystem>(scene).FirstOrDefault();
            if (eventSystem == null)
            {
                result.AddWarning("No EventSystem was found for world-space UI.");
                if (!applyFixes)
                {
                    return;
                }

                GameObject eventSystemObject = new GameObject("EventSystem");
                SceneManager.MoveGameObjectToScene(eventSystemObject, scene);
                eventSystem = eventSystemObject.AddComponent<EventSystem>();
                result.AddFix("Created EventSystem for Meta PointableCanvasModule.");
            }
            PointableCanvasModule pointableCanvasModule = eventSystem.GetComponent<PointableCanvasModule>();
            if (pointableCanvasModule == null)
            {
                result.AddWarning($"{GetPath(eventSystem.transform)} is missing Meta PointableCanvasModule.");
                if (applyFixes)
                {
                    pointableCanvasModule = Undo.AddComponent<PointableCanvasModule>(eventSystem.gameObject);
                    pointableCanvasModule.ExclusiveMode = false;
                    result.AddFix($"Added Meta PointableCanvasModule to {GetPath(eventSystem.transform)}.");
                }
            }
            else if (pointableCanvasModule.ExclusiveMode)
            {
                result.AddWarning($"{GetPath(eventSystem.transform)} PointableCanvasModule ExclusiveMode was enabled.");
                if (applyFixes)
                {
                    Undo.RecordObject(pointableCanvasModule, "Normalize Meta UI Panel Components");
                    pointableCanvasModule.ExclusiveMode = false;
                    EditorUtility.SetDirty(pointableCanvasModule);
                    result.AddFix($"Disabled ExclusiveMode on {GetPath(eventSystem.transform)} PointableCanvasModule.");
                }
            }

            foreach (BaseInputModule inputModule in eventSystem.GetComponents<BaseInputModule>())
            {
                if (inputModule == null || inputModule == pointableCanvasModule)
                {
                    continue;
                }

                string moduleName = inputModule.GetType().Name;
                if (moduleName != "InputSystemUIInputModule" && moduleName != "StandaloneInputModule")
                {
                    continue;
                }

                result.AddWarning($"{GetPath(eventSystem.transform)} has {moduleName}, which can take control before PointableCanvasModule.");
                if (applyFixes)
                {
                    Undo.RecordObject(inputModule, "Normalize Meta UI Panel Components");
                    inputModule.enabled = false;
                    EditorUtility.SetDirty(inputModule);
                    result.AddFix($"Disabled {moduleName} on {GetPath(eventSystem.transform)} so Meta pointable UI handles button presses.");
                }
            }
        }

        private static void AuditCanvas(Canvas canvas, SceneAuditResult result, bool applyFixes)
        {
            RectTransform rect = canvas.GetComponent<RectTransform>();
            string path = GetPath(canvas.transform);

            if (canvas.renderMode != RenderMode.WorldSpace)
            {
                result.AddInfo($"{path}: screen-space Canvas, skipped Meta world-space normalization.");
                return;
            }

            result.WorldSpaceCanvasCount++;

            if (canvas.worldCamera == null)
            {
                Camera camera = Camera.main ?? UnityEngine.Object.FindFirstObjectByType<Camera>();
                result.AddWarning($"{path}: worldCamera is not assigned.");
                if (applyFixes && camera != null)
                {
                    Undo.RecordObject(canvas, "Normalize Meta UI Panel Components");
                    canvas.worldCamera = camera;
                    EditorUtility.SetDirty(canvas);
                    result.AddFix($"{path}: assigned worldCamera to {GetPath(camera.transform)}.");
                }
            }

            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null)
            {
                result.AddWarning($"{path}: missing CanvasScaler.");
                if (applyFixes)
                {
                    scaler = Undo.AddComponent<CanvasScaler>(canvas.gameObject);
                    scaler.referencePixelsPerUnit = 100f;
                    scaler.dynamicPixelsPerUnit = 12f;
                    result.AddFix($"{path}: added CanvasScaler.");
                }
            }
            else if (scaler.dynamicPixelsPerUnit < 10f)
            {
                result.AddWarning($"{path}: dynamicPixelsPerUnit is low ({scaler.dynamicPixelsPerUnit:0.##}).");
                if (applyFixes)
                {
                    Undo.RecordObject(scaler, "Normalize Meta UI Panel Components");
                    scaler.dynamicPixelsPerUnit = 12f;
                    EditorUtility.SetDirty(scaler);
                    result.AddFix($"{path}: set dynamicPixelsPerUnit to 12.");
                }
            }

            GraphicRaycaster raycaster = canvas.GetComponent<GraphicRaycaster>();
            if (raycaster == null)
            {
                result.AddWarning($"{path}: missing GraphicRaycaster.");
                if (applyFixes)
                {
                    Undo.AddComponent<GraphicRaycaster>(canvas.gameObject);
                    result.AddFix($"{path}: added GraphicRaycaster.");
                }
            }

            PointableCanvas pointableCanvas = canvas.GetComponent<PointableCanvas>();
            if (pointableCanvas == null)
            {
                result.AddWarning($"{path}: missing Meta PointableCanvas.");
                if (applyFixes)
                {
                    pointableCanvas = Undo.AddComponent<PointableCanvas>(canvas.gameObject);
                    pointableCanvas.InjectCanvas(canvas);
                    result.AddFix($"{path}: added Meta PointableCanvas.");
                }
            }
            else if (applyFixes)
            {
                Undo.RecordObject(pointableCanvas, "Normalize Meta UI Panel Components");
                pointableCanvas.InjectCanvas(canvas);
                EditorUtility.SetDirty(pointableCanvas);
            }

            if (rect != null)
            {
                if (rect.sizeDelta.x < 240f || rect.sizeDelta.y < 160f)
                {
                    result.AddWarning($"{path}: Canvas size is small ({rect.sizeDelta.x:0.#} x {rect.sizeDelta.y:0.#}).");
                }

                float averageScale = (Mathf.Abs(rect.localScale.x) + Mathf.Abs(rect.localScale.y)) * 0.5f;
                if (averageScale > 0f && averageScale < 0.0003f)
                {
                    result.AddWarning($"{path}: Canvas scale is very small ({averageScale:0.000000}).");
                }
                else if (averageScale > RecommendedCanvasScale * 4f)
                {
                    result.AddWarning($"{path}: Canvas scale is large for headset UI ({averageScale:0.000000}).");
                }
            }

            if (HasPanelContent(canvas.transform) && !HasOfficialBackplate(canvas.transform))
            {
                result.AddWarning($"{path}: no UISet/UIBackplate object detected under this Canvas.");
            }
        }

        private static bool HasPanelContent(Transform root)
        {
            return root.GetComponentInChildren<Selectable>(true) != null ||
                   root.GetComponentInChildren<TMP_Text>(true) != null;
        }



        private static void ConfigureStretch(RectTransform rectTransform)
        {
            if (rectTransform == null)
            {
                return;
            }

            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
            rectTransform.anchoredPosition = Vector2.zero;
            rectTransform.sizeDelta = Vector2.zero;
            rectTransform.localRotation = Quaternion.identity;
            rectTransform.localScale = Vector3.one;
        }

        private static GameObject FindSceneObject(Scene scene, string objectName)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Transform match = FindDescendant(root.transform, objectName);
                if (match != null)
                {
                    return match.gameObject;
                }
            }

            return null;
        }

        private static Transform FindDescendant(Transform root, string objectName)
        {
            if (root.name == objectName)
            {
                return root;
            }

            foreach (Transform child in root)
            {
                Transform match = FindDescendant(child, objectName);
                if (match != null)
                {
                    return match;
                }
            }

            return null;
        }

        private static void SetLayerRecursively(GameObject target, int layer)
        {
            target.layer = layer;
            foreach (Transform child in target.transform)
            {
                SetLayerRecursively(child.gameObject, layer);
            }
        }

        private static void RepairTmpText(Scene scene, SceneAuditResult result, bool applyFixes)
        {
            TMP_Text[] texts = FindSceneComponents<TMP_Text>(scene);
            result.TextCount = texts.Length;

            foreach (TMP_Text text in texts)
            {
                string path = GetPath(text.transform);
                if (text.font == null)
                {
                    result.AddWarning($"{path}: TMP font is not assigned.");
                    if (applyFixes && TMP_Settings.defaultFontAsset != null)
                    {
                        Undo.RecordObject(text, "Normalize Meta UI Panel Components");
                        text.font = TMP_Settings.defaultFontAsset;
                        EditorUtility.SetDirty(text);
                        result.AddFix($"{path}: assigned default TMP font asset.");
                    }
                }

                if (text.fontSharedMaterial == null)
                {
                    result.AddWarning($"{path}: TMP shared material is missing.");
                    if (applyFixes)
                    {
                        Material material = text.font != null ? text.font.material : TMP_Settings.defaultFontAsset?.material;
                        if (material != null)
                        {
                            Undo.RecordObject(text, "Normalize Meta UI Panel Components");
                            text.fontSharedMaterial = material;
                            EditorUtility.SetDirty(text);
                            result.AddFix($"{path}: restored TMP shared material.");
                        }
                    }
                }

                if (!IsInsideSelectable(text.transform))
                {
                    RectTransform rect = text.GetComponent<RectTransform>();
                    if (rect != null && rect.rect.height > 0f && text.fontSize > rect.rect.height * 0.85f)
                    {
                        result.AddWarning($"{path}: text may be too tall for its RectTransform.");
                    }
                }
            }
        }

        private static void AuditButtons(Scene scene, SceneAuditResult result, bool applyFixes)
        {
            Button[] buttons = FindSceneComponents<Button>(scene);
            result.ButtonCount = buttons.Length;

            foreach (Button button in buttons)
            {
                RectTransform rect = button.GetComponent<RectTransform>();
                string path = GetPath(button.transform);
                if (rect == null)
                {
                    result.AddWarning($"{path}: Button has no RectTransform.");
                    continue;
                }

                Vector2 size = rect.rect.size;
                if (size.x < MinimumButtonWidth || size.y < MinimumButtonHeight)
                {
                    result.AddWarning($"{path}: button is small ({size.x:0.#} x {size.y:0.#}); recommended at least {MinimumButtonWidth:0} x {MinimumButtonHeight:0}.");
                }

                TMP_Text[] labels = button.GetComponentsInChildren<TMP_Text>(true);
                foreach (TMP_Text label in labels)
                {
                    if (applyFixes)
                    {
                        Undo.RecordObject(label, "Normalize Meta UI Panel Components");
                        label.raycastTarget = false;
                        label.alignment = TextAlignmentOptions.Center;
                        label.enableWordWrapping = false;
                        label.overflowMode = TextOverflowModes.Truncate;
                        EditorUtility.SetDirty(label);
                    }
                }
            }
        }

        private static void AuditButtonOverlap(Canvas[] canvases, SceneAuditResult result)
        {
            Canvas.ForceUpdateCanvases();
            foreach (Canvas canvas in canvases)
            {
                if (canvas.renderMode != RenderMode.WorldSpace)
                {
                    continue;
                }

                Button[] buttons = canvas.GetComponentsInChildren<Button>(true);
                for (int i = 0; i < buttons.Length; i++)
                {
                    RectTransform first = buttons[i].GetComponent<RectTransform>();
                    if (first == null || !buttons[i].gameObject.activeInHierarchy)
                    {
                        continue;
                    }

                    Rect firstRect = GetRectInCanvasSpace(canvas.transform, first);
                    for (int j = i + 1; j < buttons.Length; j++)
                    {
                        RectTransform second = buttons[j].GetComponent<RectTransform>();
                        if (second == null || !buttons[j].gameObject.activeInHierarchy)
                        {
                            continue;
                        }

                        Rect secondRect = GetRectInCanvasSpace(canvas.transform, second);
                        if (firstRect.width <= 0f || firstRect.height <= 0f || secondRect.width <= 0f || secondRect.height <= 0f)
                        {
                            continue;
                        }

                        Rect overlap = Intersect(firstRect, secondRect);
                        float overlapArea = overlap.width * overlap.height;
                        float smallerArea = Mathf.Min(firstRect.width * firstRect.height, secondRect.width * secondRect.height);
                        if (smallerArea > 0f && overlapArea / smallerArea > 0.2f)
                        {
                            result.AddWarning($"{GetPath(buttons[i].transform)} overlaps {GetPath(buttons[j].transform)}.");
                        }
                    }
                }
            }
        }

        private static Rect GetRectInCanvasSpace(Transform canvasTransform, RectTransform rectTransform)
        {
            Vector3[] corners = new Vector3[4];
            rectTransform.GetWorldCorners(corners);
            Vector3 first = canvasTransform.InverseTransformPoint(corners[0]);
            Vector3 third = canvasTransform.InverseTransformPoint(corners[2]);
            float xMin = Mathf.Min(first.x, third.x);
            float xMax = Mathf.Max(first.x, third.x);
            float yMin = Mathf.Min(first.y, third.y);
            float yMax = Mathf.Max(first.y, third.y);
            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        private static Rect Intersect(Rect first, Rect second)
        {
            float xMin = Mathf.Max(first.xMin, second.xMin);
            float xMax = Mathf.Min(first.xMax, second.xMax);
            float yMin = Mathf.Max(first.yMin, second.yMin);
            float yMax = Mathf.Min(first.yMax, second.yMax);
            if (xMax <= xMin || yMax <= yMin)
            {
                return Rect.zero;
            }

            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        private static bool HasOfficialBackplate(Transform root)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name.Contains("UIBackplate", StringComparison.OrdinalIgnoreCase) ||
                    child.CompareTag("QDSUIBackplateGradient"))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsInsideSelectable(Transform transform)
        {
            Transform current = transform;
            while (current != null)
            {
                if (current.GetComponent<Selectable>() != null)
                {
                    return true;
                }

                current = current.parent;
            }

            return false;
        }

        private static T[] FindSceneComponents<T>(Scene scene) where T : UnityEngine.Object
        {
            List<T> components = new List<T>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                components.AddRange(root.GetComponentsInChildren<T>(true));
            }

            return components.ToArray();
        }

        private static string GetPath(Transform transform)
        {
            if (transform == null)
            {
                return "(null)";
            }

            Stack<string> names = new Stack<string>();
            Transform current = transform;
            while (current != null)
            {
                names.Push(current.name);
                current = current.parent;
            }

            return string.Join("/", names);
        }

        private static void WriteReport(List<SceneAuditResult> results, bool applyFixes)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
            using StreamWriter writer = new StreamWriter(ReportPath, false);

            writer.WriteLine("# Meta UI Panel Audit");
            writer.WriteLine();
            writer.WriteLine($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            writer.WriteLine($"Mode: {(applyFixes ? "normalize" : "audit")}");
            writer.WriteLine($"Scenes: {results.Count}");
            writer.WriteLine($"Total fixes: {results.Sum(result => result.Fixes.Count)}");
            writer.WriteLine($"Total warnings: {results.Sum(result => result.Warnings.Count)}");
            writer.WriteLine();

            foreach (SceneAuditResult result in results)
            {
                writer.WriteLine($"## {Path.GetFileNameWithoutExtension(result.ScenePath)}");
                writer.WriteLine();
                writer.WriteLine($"- Path: `{result.ScenePath}`");
                writer.WriteLine($"- Canvases: {result.CanvasCount}");
                writer.WriteLine($"- World-space Canvases: {result.WorldSpaceCanvasCount}");
                writer.WriteLine($"- Buttons: {result.ButtonCount}");
                writer.WriteLine($"- TMP Texts: {result.TextCount}");
                writer.WriteLine($"- Modified: {(result.Modified ? "yes" : "no")}");
                writer.WriteLine();

                WriteSection(writer, "Errors", result.Errors);
                WriteSection(writer, "Fixes", result.Fixes);
                WriteSection(writer, "Warnings", result.Warnings);
                WriteSection(writer, "Info", result.Info, maxItems: 8);
            }
        }

        private static void WriteSection(StreamWriter writer, string title, List<string> items, int maxItems = 40)
        {
            writer.WriteLine($"### {title}");
            writer.WriteLine();
            if (items.Count == 0)
            {
                writer.WriteLine("- None");
                writer.WriteLine();
                return;
            }

            foreach (string item in items.Take(maxItems))
            {
                writer.WriteLine($"- {item}");
            }

            if (items.Count > maxItems)
            {
                writer.WriteLine($"- ... {items.Count - maxItems} more");
            }

            writer.WriteLine();
        }

        private sealed class SceneAuditResult
        {
            public SceneAuditResult(string scenePath)
            {
                ScenePath = scenePath;
            }

            public string ScenePath { get; }
            public int CanvasCount { get; set; }
            public int WorldSpaceCanvasCount { get; set; }
            public int ButtonCount { get; set; }
            public int TextCount { get; set; }
            public bool Modified => Fixes.Count > 0;
            public List<string> Errors { get; } = new List<string>();
            public List<string> Fixes { get; } = new List<string>();
            public List<string> Warnings { get; } = new List<string>();
            public List<string> Info { get; } = new List<string>();

            public void AddError(string message)
            {
                Errors.Add(message);
            }

            public void AddFix(string message)
            {
                Fixes.Add(message);
            }

            public void AddWarning(string message)
            {
                Warnings.Add(message);
            }

            public void AddInfo(string message)
            {
                Info.Add(message);
            }
        }
    }
}
