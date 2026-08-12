using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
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
    public static class ExerciseScene4MetaUIPanelAuditAndTrial
    {
        private const string AuditReportPath = "docs/diagnostics/ui_panels/exercisescene4-current-ui-panel-audit.md";
        private const string TrialPanelName = "TutorialPanel";

        private static readonly Color BackplateColor = new Color(0.035f, 0.041f, 0.05f, 0.96f);
        private static readonly Color PrimaryButtonColor = new Color(0.0f, 0.42f, 0.95f, 1f);
        private static readonly Color SecondaryButtonColor = new Color(0.14f, 0.16f, 0.20f, 1f);
        private static readonly Color TextColor = new Color(0.96f, 0.98f, 1f, 1f);
        private static readonly Color MutedTextColor = new Color(0.78f, 0.84f, 0.90f, 1f);

        [MenuItem("Tools/TryAR/UI/Audit Current Scene UI Panels Detailed")]
        public static void AuditCurrentScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            WriteAudit(scene, "audit");
            Debug.Log($"[ExerciseScene4MetaUIPanelAuditAndTrial] Wrote UI panel audit: {AuditReportPath}");
        }

        [MenuItem("Tools/TryAR/UI/Trial Rebuild Existing TutorialPanel Meta Style")]
        public static void TrialRebuildTutorialPanel()
        {
            Scene scene = SceneManager.GetActiveScene();
            WriteAudit(scene, "before trial rebuild");

            GameObject panel = FindSceneObject(scene, TrialPanelName);
            if (panel == null)
            {
                Debug.LogError($"[ExerciseScene4MetaUIPanelAuditAndTrial] Existing panel not found: {TrialPanelName}");
                return;
            }

            PanelCounts before = CountPanel(panel);
            ApplyMetaStyleToTutorialPanel(panel);
            EnsureMetaWorldCanvasSupport(panel);
            PanelCounts after = CountPanel(panel);

            if (!before.SameFunctionalCounts(after))
            {
                Debug.LogError(
                    $"[ExerciseScene4MetaUIPanelAuditAndTrial] Functional count changed on {TrialPanelName}. " +
                    $"Before={before.ToShortString()}, After={after.ToShortString()}");
                return;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            WriteAudit(scene, "after trial rebuild");
            Debug.Log(
                $"[ExerciseScene4MetaUIPanelAuditAndTrial] Rebuilt existing {TrialPanelName} using Meta-style layout. " +
                $"Functional counts preserved: {after.ToShortString()}");
        }

        private static void ApplyMetaStyleToTutorialPanel(GameObject panel)
        {
            RectTransform panelRect = EnsureRect(panel);
            Undo.RecordObject(panelRect, "Trial rebuild TutorialPanel Meta style");
            panelRect.sizeDelta = new Vector2(760f, 320f);
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            EditorUtility.SetDirty(panelRect);

            Image backplate = EnsureComponent<Image>(panel);
            Undo.RecordObject(backplate, "Trial rebuild TutorialPanel Meta style");
            backplate.color = BackplateColor;
            backplate.raycastTarget = true;
            EditorUtility.SetDirty(backplate);

            CanvasGroup group = EnsureComponent<CanvasGroup>(panel);
            Undo.RecordObject(group, "Trial rebuild TutorialPanel Meta style");
            group.alpha = 1f;
            group.interactable = true;
            group.blocksRaycasts = true;
            EditorUtility.SetDirty(group);

            GameObject contentRoot = FindOrCreateChild(panel.transform, "MetaContentRoot");
            RectTransform contentRect = EnsureRect(contentRoot);
            ConfigureStretch(contentRect, new RectOffset(44, 44, 32, 32));

            VerticalLayoutGroup vertical = EnsureComponent<VerticalLayoutGroup>(contentRoot);
            Undo.RecordObject(vertical, "Trial rebuild TutorialPanel Meta style");
            vertical.padding = new RectOffset(0, 0, 0, 0);
            vertical.spacing = 20f;
            vertical.childAlignment = TextAnchor.MiddleCenter;
            vertical.childControlWidth = true;
            vertical.childControlHeight = true;
            vertical.childForceExpandWidth = true;
            vertical.childForceExpandHeight = false;
            EditorUtility.SetDirty(vertical);

            ContentSizeFitter fitter = contentRoot.GetComponent<ContentSizeFitter>();
            if (fitter != null)
            {
                UnityEngine.Object.DestroyImmediate(fitter);
            }

            GameObject textStack = FindOrCreateChild(contentRoot.transform, "TextStack");
            RectTransform textStackRect = EnsureRect(textStack);
            LayoutElement textStackLayout = EnsureComponent<LayoutElement>(textStack);
            Undo.RecordObject(textStackLayout, "Trial rebuild TutorialPanel Meta style");
            textStackLayout.minHeight = 160f;
            textStackLayout.preferredHeight = 170f;
            textStackLayout.flexibleWidth = 1f;
            EditorUtility.SetDirty(textStackLayout);

            VerticalLayoutGroup textLayout = EnsureComponent<VerticalLayoutGroup>(textStack);
            Undo.RecordObject(textLayout, "Trial rebuild TutorialPanel Meta style");
            textLayout.spacing = 12f;
            textLayout.childAlignment = TextAnchor.MiddleCenter;
            textLayout.childControlWidth = true;
            textLayout.childControlHeight = true;
            textLayout.childForceExpandWidth = true;
            textLayout.childForceExpandHeight = false;
            EditorUtility.SetDirty(textLayout);

            Transform stepText = FindChild(panel.transform, "StepIndicatorText");
            Transform instructionText = FindChild(panel.transform, "InstructionText");
            if (stepText != null)
            {
                Undo.SetTransformParent(stepText, textStack.transform, "Move TutorialPanel step text into Meta layout");
                ConfigureTextBlock(stepText.GetComponent<TextMeshProUGUI>(), 24f, FontStyles.Bold, TextAlignmentOptions.Center, TextColor, 44f);
            }

            if (instructionText != null)
            {
                Undo.SetTransformParent(instructionText, textStack.transform, "Move TutorialPanel instruction text into Meta layout");
                ConfigureTextBlock(instructionText.GetComponent<TextMeshProUGUI>(), 22f, FontStyles.Normal, TextAlignmentOptions.Center, MutedTextColor, 112f);
            }

            ConfigureStretch(textStackRect, new RectOffset(0, 0, 0, 0));

            GameObject actionRow = FindOrCreateChild(contentRoot.transform, "ActionRow");
            RectTransform actionRect = EnsureRect(actionRow);
            LayoutElement actionLayout = EnsureComponent<LayoutElement>(actionRow);
            Undo.RecordObject(actionLayout, "Trial rebuild TutorialPanel Meta style");
            actionLayout.minHeight = 64f;
            actionLayout.preferredHeight = 64f;
            actionLayout.flexibleWidth = 1f;
            EditorUtility.SetDirty(actionLayout);

            HorizontalLayoutGroup actions = EnsureComponent<HorizontalLayoutGroup>(actionRow);
            Undo.RecordObject(actions, "Trial rebuild TutorialPanel Meta style");
            actions.spacing = 20f;
            actions.childAlignment = TextAnchor.MiddleCenter;
            actions.childControlWidth = false;
            actions.childControlHeight = false;
            actions.childForceExpandWidth = false;
            actions.childForceExpandHeight = false;
            EditorUtility.SetDirty(actions);
            ConfigureStretch(actionRect, new RectOffset(0, 0, 0, 0));

            ConfigureButton(panel.transform, actionRow.transform, "SkipTutorialButton", SecondaryButtonColor, 180f, 56f);
            ConfigureButton(panel.transform, actionRow.transform, "StartExerciseButton", PrimaryButtonColor, 220f, 56f);
        }

        private static void ConfigureTextBlock(
            TextMeshProUGUI text,
            float fontSize,
            FontStyles style,
            TextAlignmentOptions alignment,
            Color color,
            float height)
        {
            if (text == null)
            {
                return;
            }

            Undo.RecordObject(text, "Trial rebuild TutorialPanel Meta style");
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            text.enableWordWrapping = true;
            text.overflowMode = TextOverflowModes.Ellipsis;
            if (text.font == null)
            {
                text.font = TMP_Settings.defaultFontAsset;
            }
            EditorUtility.SetDirty(text);

            RectTransform rect = EnsureRect(text.gameObject);
            Undo.RecordObject(rect, "Trial rebuild TutorialPanel Meta style");
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(0f, height);
            EditorUtility.SetDirty(rect);

            LayoutElement layout = EnsureComponent<LayoutElement>(text.gameObject);
            Undo.RecordObject(layout, "Trial rebuild TutorialPanel Meta style");
            layout.minHeight = height;
            layout.preferredHeight = height;
            layout.flexibleWidth = 1f;
            EditorUtility.SetDirty(layout);
        }

        private static void ConfigureButton(Transform searchRoot, Transform actionRow, string name, Color color, float width, float height)
        {
            Transform buttonTransform = FindChild(searchRoot, name);
            if (buttonTransform == null)
            {
                return;
            }

            Undo.SetTransformParent(buttonTransform, actionRow, $"Move {name} into Meta action row");
            RectTransform rect = EnsureRect(buttonTransform.gameObject);
            Undo.RecordObject(rect, "Trial rebuild TutorialPanel Meta style");
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(width, height);
            rect.localScale = Vector3.one;
            EditorUtility.SetDirty(rect);

            Image image = buttonTransform.GetComponent<Image>();
            if (image != null)
            {
                Undo.RecordObject(image, "Trial rebuild TutorialPanel Meta style");
                image.color = color;
                image.raycastTarget = true;
                EditorUtility.SetDirty(image);
            }

            LayoutElement layout = EnsureComponent<LayoutElement>(buttonTransform.gameObject);
            Undo.RecordObject(layout, "Trial rebuild TutorialPanel Meta style");
            layout.minWidth = width;
            layout.preferredWidth = width;
            layout.minHeight = height;
            layout.preferredHeight = height;
            EditorUtility.SetDirty(layout);

            TextMeshProUGUI label = buttonTransform.GetComponentInChildren<TextMeshProUGUI>(true);
            ConfigureTextBlock(label, 20f, FontStyles.Bold, TextAlignmentOptions.Center, TextColor, height - 10f);
        }

        private static void EnsureMetaWorldCanvasSupport(GameObject panel)
        {
            Canvas canvas = panel.GetComponentInParent<Canvas>(true);
            if (canvas == null)
            {
                return;
            }

            Undo.RecordObject(canvas, "Ensure Meta world canvas support");
            canvas.renderMode = RenderMode.WorldSpace;
            if (canvas.worldCamera == null)
            {
                canvas.worldCamera = Camera.main ?? UnityEngine.Object.FindFirstObjectByType<Camera>();
            }
            EditorUtility.SetDirty(canvas);

            CanvasScaler scaler = EnsureComponent<CanvasScaler>(canvas.gameObject);
            Undo.RecordObject(scaler, "Ensure Meta world canvas support");
            scaler.referencePixelsPerUnit = 100f;
            scaler.dynamicPixelsPerUnit = Mathf.Max(12f, scaler.dynamicPixelsPerUnit);
            EditorUtility.SetDirty(scaler);

            EnsureComponent<GraphicRaycaster>(canvas.gameObject);
            PointableCanvas pointable = canvas.GetComponent<PointableCanvas>();
            if (pointable == null)
            {
                pointable = Undo.AddComponent<PointableCanvas>(canvas.gameObject);
            }
            pointable.InjectCanvas(canvas);
            EditorUtility.SetDirty(pointable);

            EventSystem eventSystem = UnityEngine.Object.FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include);
            if (eventSystem == null)
            {
                GameObject eventSystemObject = new GameObject("EventSystem");
                Undo.RegisterCreatedObjectUndo(eventSystemObject, "Create Meta EventSystem");
                eventSystem = eventSystemObject.AddComponent<EventSystem>();
                SceneManager.MoveGameObjectToScene(eventSystemObject, panel.scene);
            }

            PointableCanvasModule module = eventSystem.GetComponent<PointableCanvasModule>();
            if (module == null)
            {
                module = Undo.AddComponent<PointableCanvasModule>(eventSystem.gameObject);
            }
            module.ExclusiveMode = false;
            EditorUtility.SetDirty(module);
        }

        private static void WriteAudit(Scene scene, string mode)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(AuditReportPath));
            List<GameObject> panels = FindPanels(scene);

            using StreamWriter writer = new StreamWriter(AuditReportPath, false, Encoding.UTF8);
            writer.WriteLine("# ExerciseScene4 Current UI Panel Audit");
            writer.WriteLine();
            writer.WriteLine($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            writer.WriteLine($"Mode: {mode}");
            writer.WriteLine($"Target scene: {scene.name}");
            writer.WriteLine($"Scene path: `{scene.path}`");
            writer.WriteLine($"Detected UI panels: {panels.Count}");
            writer.WriteLine();

            foreach (GameObject panel in panels.OrderBy(GetPath, StringComparer.OrdinalIgnoreCase))
            {
                WritePanelAudit(writer, scene, panel);
            }

            writer.WriteLine("## Meta UI Set Availability");
            writer.WriteLine();
            writer.WriteLine("- Backplate: `Assets/UISet/Prefabs/Backplate/EmptyUIBackplateWithCanvas.prefab`");
            writer.WriteLine("- Unity UI Buttons: `Assets/UISet/Prefabs/Button/UnityUIButtonBased/*.prefab`");
            writer.WriteLine("- Text input: `Assets/UISet/Prefabs/TextInputField/TextInputField.prefab`");
            writer.WriteLine("- Current trial target: existing `TutorialPanel` only");
            writer.WriteLine();
        }

        private static void WritePanelAudit(StreamWriter writer, Scene scene, GameObject panel)
        {
            Canvas canvas = panel.GetComponentInParent<Canvas>(true);
            PanelCounts counts = CountPanel(panel);
            writer.WriteLine($"## {panel.name}");
            writer.WriteLine();
            writer.WriteLine($"- GameObject: `{GetPath(panel)}`");
            writer.WriteLine($"- Prefab status: {GetPrefabStatus(panel)}");
            writer.WriteLine($"- Parent Canvas: `{(canvas != null ? GetPath(canvas.gameObject) : "(none)")}`");
            writer.WriteLine($"- Canvas Render Mode: {(canvas != null ? canvas.renderMode.ToString() : "(none)")}");
            writer.WriteLine($"- Buttons: {counts.Buttons}");
            writer.WriteLine($"- TextMeshProUGUI: {counts.TmpTexts}");
            writer.WriteLine($"- Legacy Text: {counts.LegacyTexts}");
            writer.WriteLine($"- Image / Icon: {counts.Images}");
            writer.WriteLine($"- Input elements: {counts.Inputs}");
            writer.WriteLine($"- Related Controller / Script: {string.Join(", ", FindRelatedScripts(scene, panel))}");
            writer.WriteLine();
            writer.WriteLine("### Child Elements");
            writer.WriteLine();
            foreach (string line in DescribeChildren(panel.transform, 0, 3))
            {
                writer.WriteLine($"- {line}");
            }
            writer.WriteLine();
            writer.WriteLine("### Button Events");
            writer.WriteLine();
            Button[] buttons = panel.GetComponentsInChildren<Button>(true);
            if (buttons.Length == 0)
            {
                writer.WriteLine("- None");
            }
            else
            {
                foreach (Button button in buttons.OrderBy(button => GetPath(button.gameObject), StringComparer.OrdinalIgnoreCase))
                {
                    writer.WriteLine($"- `{GetPath(button.gameObject)}`");
                    List<string> events = DescribeButtonEvents(button);
                    foreach (string eventLine in events)
                    {
                        writer.WriteLine($"  - {eventLine}");
                    }
                }
            }
            writer.WriteLine();
            writer.WriteLine("### Custom Design Notes");
            writer.WriteLine();
            foreach (string note in FindCustomDesignNotes(panel, canvas))
            {
                writer.WriteLine($"- {note}");
            }
            writer.WriteLine();
            writer.WriteLine("### Meta UI Set Replacement Direction");
            writer.WriteLine();
            writer.WriteLine("- Keep this panel GameObject and serialized references stable.");
            writer.WriteLine("- Preserve Button/TMP/Input counts and persistent `Button.onClick` targets.");
            writer.WriteLine("- Use the existing panel Image as a Meta-style backplate when replacing the visual shell.");
            writer.WriteLine("- Move existing children into layout-only containers only when the same objects and events remain connected.");
            writer.WriteLine("- Ensure the parent Canvas stays World Space with GraphicRaycaster, CanvasScaler, PointableCanvas, EventSystem, and PointableCanvasModule.");
            writer.WriteLine();
        }

        private static List<GameObject> FindPanels(Scene scene)
        {
            List<GameObject> panels = new List<GameObject>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (RectTransform rect in root.GetComponentsInChildren<RectTransform>(true))
                {
                    if (!rect.name.Contains("Panel", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (rect.GetComponent<Button>() != null ||
                        rect.GetComponent<TMP_InputField>() != null ||
                        rect.GetComponent<InputField>() != null)
                    {
                        continue;
                    }

                    if (rect.GetComponentInParent<Canvas>(true) == null)
                    {
                        continue;
                    }

                    if (rect.GetComponentsInChildren<Button>(true).Length == 0 &&
                        rect.GetComponentsInChildren<TextMeshProUGUI>(true).Length == 0 &&
                        rect.GetComponentsInChildren<TMP_InputField>(true).Length == 0)
                    {
                        continue;
                    }

                    panels.Add(rect.gameObject);
                }
            }

            return panels.Distinct().ToList();
        }

        private static IEnumerable<string> DescribeChildren(Transform transform, int depth, int maxDepth)
        {
            if (depth >= maxDepth)
            {
                yield break;
            }

            foreach (Transform child in transform)
            {
                string components = string.Join(", ",
                    child.GetComponents<Component>()
                        .Where(component => component != null)
                        .Select(component => component.GetType().Name)
                        .Where(name => name != "Transform" && name != "RectTransform")
                        .Distinct());
                yield return $"{new string(' ', depth * 2)}`{child.name}` ({components})";

                foreach (string nested in DescribeChildren(child, depth + 1, maxDepth))
                {
                    yield return nested;
                }
            }
        }

        private static List<string> DescribeButtonEvents(Button button)
        {
            List<string> events = new List<string>();
            int persistentCount = button.onClick.GetPersistentEventCount();
            if (persistentCount == 0)
            {
                events.Add("Persistent events: none");
                return events;
            }

            for (int i = 0; i < persistentCount; i++)
            {
                UnityEngine.Object target = button.onClick.GetPersistentTarget(i);
                string method = button.onClick.GetPersistentMethodName(i);
                string targetName = target != null ? $"{target.name} ({target.GetType().Name})" : "(missing target)";
                events.Add($"{targetName}.{method}");
            }

            return events;
        }

        private static IEnumerable<string> FindCustomDesignNotes(GameObject panel, Canvas canvas)
        {
            if (panel.GetComponent<Image>() != null && !HasUiSetBackplateMarker(panel.transform))
            {
                yield return "Panel visual uses a local Image color as a custom backplate rather than a UISet/QDS backplate marker.";
            }

            if (panel.GetComponent<VerticalLayoutGroup>() == null &&
                panel.GetComponentInChildren<LayoutGroup>(true) == null)
            {
                yield return "Child layout is mostly manual RectTransform placement.";
            }

            if (canvas != null && canvas.renderMode != RenderMode.WorldSpace)
            {
                yield return "Canvas is not World Space.";
            }

            if (canvas != null && canvas.GetComponent<PointableCanvas>() == null)
            {
                yield return "Parent Canvas is missing Meta PointableCanvas.";
            }

            if (!FindCustomDesignNotesRaw(panel, canvas).Any())
            {
                yield return "No major custom-design issue detected by this audit.";
            }
        }

        private static IEnumerable<string> FindCustomDesignNotesRaw(GameObject panel, Canvas canvas)
        {
            if (panel.GetComponent<Image>() != null && !HasUiSetBackplateMarker(panel.transform))
            {
                yield return "custom image backplate";
            }

            if (panel.GetComponent<VerticalLayoutGroup>() == null &&
                panel.GetComponentInChildren<LayoutGroup>(true) == null)
            {
                yield return "manual rect layout";
            }

            if (canvas != null && canvas.renderMode != RenderMode.WorldSpace)
            {
                yield return "not world-space";
            }

            if (canvas != null && canvas.GetComponent<PointableCanvas>() == null)
            {
                yield return "missing pointable canvas";
            }
        }

        private static bool HasUiSetBackplateMarker(Transform root)
        {
            return root.GetComponentsInChildren<Transform>(true)
                .Any(child => child.name.Contains("UIBackplate", StringComparison.OrdinalIgnoreCase) ||
                              child.CompareTag("QDSUIBackplateGradient"));
        }

        private static List<string> FindRelatedScripts(Scene scene, GameObject panel)
        {
            HashSet<string> names = new HashSet<string>();
            foreach (MonoBehaviour behaviour in panel.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour != null)
                {
                    names.Add($"{behaviour.GetType().Name} on `{GetPath(behaviour.gameObject)}`");
                }
            }

            Transform[] descendants = panel.GetComponentsInChildren<Transform>(true);
            HashSet<UnityEngine.Object> descendantObjects = new HashSet<UnityEngine.Object>(descendants.Select(item => item.gameObject));
            foreach (Transform descendant in descendants)
            {
                foreach (Component component in descendant.GetComponents<Component>())
                {
                    if (component != null)
                    {
                        descendantObjects.Add(component);
                    }
                }
            }

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (MonoBehaviour behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (behaviour == null)
                    {
                        continue;
                    }

                    SerializedObject serialized = new SerializedObject(behaviour);
                    SerializedProperty iterator = serialized.GetIterator();
                    bool enterChildren = true;
                    while (iterator.NextVisible(enterChildren))
                    {
                        enterChildren = false;
                        if (iterator.propertyType != SerializedPropertyType.ObjectReference)
                        {
                            continue;
                        }

                        UnityEngine.Object reference = iterator.objectReferenceValue;
                        if (reference != null && descendantObjects.Contains(reference))
                        {
                            names.Add($"{behaviour.GetType().Name} references `{iterator.propertyPath}`");
                        }
                    }
                }
            }

            return names.Count > 0 ? names.OrderBy(name => name, StringComparer.OrdinalIgnoreCase).ToList() : new List<string> { "None detected" };
        }

        private static PanelCounts CountPanel(GameObject panel)
        {
            return new PanelCounts
            {
                Buttons = panel.GetComponentsInChildren<Button>(true).Length,
                TmpTexts = panel.GetComponentsInChildren<TextMeshProUGUI>(true).Length,
                LegacyTexts = panel.GetComponentsInChildren<Text>(true).Length,
                Images = panel.GetComponentsInChildren<Image>(true).Length,
                Inputs = panel.GetComponentsInChildren<TMP_InputField>(true).Length +
                         panel.GetComponentsInChildren<InputField>(true).Length
            };
        }

        private static string GetPrefabStatus(GameObject obj)
        {
            PrefabInstanceStatus status = PrefabUtility.GetPrefabInstanceStatus(obj);
            if (status == PrefabInstanceStatus.NotAPrefab)
            {
                return "Not a prefab instance";
            }

            UnityEngine.Object source = PrefabUtility.GetCorrespondingObjectFromSource(obj);
            string sourcePath = source != null ? AssetDatabase.GetAssetPath(source) : "(missing source)";
            return $"{status}, source `{sourcePath}`";
        }

        private static GameObject FindSceneObject(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Transform match = FindChild(root.transform, name);
                if (match != null)
                {
                    return match.gameObject;
                }
            }

            return null;
        }

        private static Transform FindChild(Transform root, string name)
        {
            if (root.name == name)
            {
                return root;
            }

            foreach (Transform child in root)
            {
                Transform match = FindChild(child, name);
                if (match != null)
                {
                    return match;
                }
            }

            return null;
        }

        private static GameObject FindOrCreateChild(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child != null)
            {
                return child.gameObject;
            }

            GameObject created = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(created, $"Create {name}");
            created.transform.SetParent(parent, false);
            return created;
        }

        private static RectTransform EnsureRect(GameObject obj)
        {
            RectTransform rect = obj.GetComponent<RectTransform>();
            if (rect == null)
            {
                rect = Undo.AddComponent<RectTransform>(obj);
            }

            return rect;
        }

        private static T EnsureComponent<T>(GameObject obj) where T : Component
        {
            T component = obj.GetComponent<T>();
            if (component == null)
            {
                component = Undo.AddComponent<T>(obj);
            }

            return component;
        }

        private static void ConfigureStretch(RectTransform rect, RectOffset padding)
        {
            Undo.RecordObject(rect, "Configure Meta layout stretch");
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(padding.left, padding.bottom);
            rect.offsetMax = new Vector2(-padding.right, -padding.top);
            rect.anchoredPosition = Vector2.zero;
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;
            EditorUtility.SetDirty(rect);
        }

        private static string GetPath(GameObject obj)
        {
            return GetPath(obj.transform);
        }

        private static string GetPath(Transform transform)
        {
            Stack<string> names = new Stack<string>();
            Transform current = transform;
            while (current != null)
            {
                names.Push(current.name);
                current = current.parent;
            }

            return string.Join("/", names);
        }

        private struct PanelCounts
        {
            public int Buttons;
            public int TmpTexts;
            public int LegacyTexts;
            public int Images;
            public int Inputs;

            public bool SameFunctionalCounts(PanelCounts other)
            {
                return Buttons == other.Buttons &&
                       TmpTexts == other.TmpTexts &&
                       LegacyTexts == other.LegacyTexts &&
                       Inputs == other.Inputs;
            }

            public string ToShortString()
            {
                return $"Buttons={Buttons}, TMP={TmpTexts}, LegacyText={LegacyTexts}, Images={Images}, Inputs={Inputs}";
            }
        }
    }
}
