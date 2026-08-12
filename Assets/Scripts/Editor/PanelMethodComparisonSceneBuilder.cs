using System.IO;
using Oculus.Interaction;
using Oculus.Interaction.HandGrab;
using TMPro;
using TryAR.UI.MovablePanels;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TryAR.EditorTools
{
    public static class PanelMethodComparisonSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/PanelMethodComparison.unity";
        private static readonly Vector2 PanelSize = new Vector2(520f, 360f);
        private static readonly Vector3 PanelScale = Vector3.one * 0.001f;

        [MenuItem("Tools/TryAR/Create Panel Method Comparison Scene")]
        public static void CreateScene()
        {
            Directory.CreateDirectory("Assets/Scenes");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            EditorSceneManager.SetActiveScene(scene);
            Camera camera = CreateCamera();
            CreateLight();
            CreateEventSystem();

            GameObject root = new GameObject("PanelMethodComparisonRoot");
            root.transform.position = Vector3.zero;

            CreateMetaGrabbablePanel(root.transform, new Vector3(-0.72f, 1.42f, 2.45f), camera);
            CreateUguiDragPanel(root.transform, new Vector3(0f, 1.42f, 2.45f), camera);
            CreateOverlayCanvasPanel(root.transform, new Vector3(0.72f, 1.42f, 2.45f), camera);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"Panel method comparison scene created: {ScenePath}");
        }

        [MenuItem("Tools/TryAR/Add Panel Method Comparison To Current Scene")]
        public static void AddToCurrentScene()
        {
            Camera camera = Camera.main ?? Object.FindFirstObjectByType<Camera>();
            if (camera == null)
            {
                camera = CreateCamera();
            }

            if (Object.FindFirstObjectByType<EventSystem>() == null)
            {
                CreateEventSystem();
            }

            GameObject existing = GameObject.Find("PanelMethodComparisonRoot");
            if (existing != null)
            {
                Object.DestroyImmediate(existing);
            }

            GameObject root = new GameObject("PanelMethodComparisonRoot");
            CreateMetaGrabbablePanel(root.transform, new Vector3(-0.72f, 1.42f, 2.45f), camera);
            CreateUguiDragPanel(root.transform, new Vector3(0f, 1.42f, 2.45f), camera);
            CreateOverlayCanvasPanel(root.transform, new Vector3(0.72f, 1.42f, 2.45f), camera);

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("Panel method comparison root added to the current scene.");
        }

        private static Camera CreateCamera()
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetPositionAndRotation(new Vector3(0f, 1.42f, -2.2f), Quaternion.identity);

            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 100f;
            camera.fieldOfView = 55f;

            AudioListener listener = cameraObject.AddComponent<AudioListener>();
            listener.enabled = true;

            return camera;
        }

        private static void CreateLight()
        {
            GameObject lightObject = new GameObject("Directional Light");
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
        }

        private static void CreateEventSystem()
        {
            GameObject eventSystemObject = new GameObject("EventSystem");
            eventSystemObject.AddComponent<EventSystem>();

            InputSystemUIInputModule inputSystemModule = eventSystemObject.AddComponent<InputSystemUIInputModule>();
            inputSystemModule.AssignDefaultActions();

            PointableCanvasModule pointableCanvasModule = eventSystemObject.AddComponent<PointableCanvasModule>();
            pointableCanvasModule.ExclusiveMode = false;
        }

        private static void CreateMetaGrabbablePanel(Transform parent, Vector3 position, Camera camera)
        {
            GameObject root = CreatePanelRoot(parent, "Method01_MetaInteractionSDK_Grabbable", position);
            Canvas canvas = CreatePanelCanvas(root.transform, camera, "Meta Grab", "A physical panel root with Interaction SDK grab components.", new Color(0.08f, 0.11f, 0.16f, 0.96f), new Color(0.11f, 0.29f, 0.46f, 1f));

            AddPanelLine(canvas.transform, "GrabRoot: Grabbable + GrabInteractable + HandGrabInteractable");
            AddPanelLine(canvas.transform, "Useful when the whole panel should behave like a 3D object.");
            AddButton(canvas.transform, "GrabTargetButton", "Sample Action", new Color(0.1f, 0.5f, 0.85f, 1f));

            Rigidbody rigidbody = root.AddComponent<Rigidbody>();
            rigidbody.useGravity = false;
            rigidbody.isKinematic = true;

            BoxCollider collider = root.AddComponent<BoxCollider>();
            collider.size = new Vector3(0.56f, 0.42f, 0.04f);
            collider.center = Vector3.zero;

            Grabbable grabbable = root.AddComponent<Grabbable>();
            grabbable.InjectOptionalRigidbody(rigidbody);
            grabbable.InjectOptionalThrowWhenUnselected(false);
            grabbable.InjectOptionalKinematicWhileSelected(true);

            GrabFreeTransformer transformer = root.AddComponent<GrabFreeTransformer>();
            grabbable.InjectOptionalOneGrabTransformer(transformer);
            grabbable.InjectOptionalTwoGrabTransformer(transformer);

            GrabInteractable grabInteractable = root.AddComponent<GrabInteractable>();
            grabInteractable.InjectRigidbody(rigidbody);
            grabInteractable.InjectOptionalPointableElement(grabbable);

            HandGrabInteractable handGrabInteractable = root.AddComponent<HandGrabInteractable>();
            handGrabInteractable.InjectRigidbody(rigidbody);
            handGrabInteractable.InjectOptionalPointableElement(grabbable);

            DistanceGrabInteractable distanceGrabInteractable = root.AddComponent<DistanceGrabInteractable>();
            distanceGrabInteractable.InjectRigidbody(rigidbody);
            distanceGrabInteractable.InjectOptionalGrabSource(root.transform);
            distanceGrabInteractable.InjectOptionalPointableElement(grabbable);
        }

        private static void CreateUguiDragPanel(Transform parent, Vector3 position, Camera camera)
        {
            GameObject root = CreatePanelRoot(parent, "Method02_UnityUGUI_DragHandle", position);
            Canvas canvas = CreatePanelCanvas(root.transform, camera, "UGUI Drag", "A standard world-space Canvas moved by a drag handle.", new Color(0.12f, 0.10f, 0.08f, 0.96f), new Color(0.48f, 0.26f, 0.08f, 1f));

            AddPanelLine(canvas.transform, "Header object: IBeginDragHandler + IDragHandler");
            AddPanelLine(canvas.transform, "Good for adapting the existing ExercisePanel child panels.");
            AddButton(canvas.transform, "DragTargetButton", "Sample Button", new Color(0.72f, 0.36f, 0.08f, 1f));

            WorldSpacePanelDragHandle dragHandle = FindHeader(canvas).gameObject.AddComponent<WorldSpacePanelDragHandle>();
            dragHandle.SetTarget(root.transform);
            dragHandle.SetEventCamera(camera);
        }

        private static void CreateOverlayCanvasPanel(Transform parent, Vector3 position, Camera camera)
        {
            GameObject root = CreatePanelRoot(parent, "Method03_Meta_OVROverlayCanvas", position);
            Canvas canvas = CreatePanelCanvas(root.transform, camera, "Overlay Canvas", "A flat OVROverlayCanvas surface with drag and resize handles.", new Color(0.08f, 0.12f, 0.10f, 0.96f), new Color(0.08f, 0.40f, 0.26f, 1f));

            OVROverlayCanvas overlayCanvas = canvas.gameObject.AddComponent<OVROverlayCanvas>();
            overlayCanvas.rectTransform = canvas.GetComponent<RectTransform>();
            overlayCanvas.overlayType = OVROverlay.OverlayType.Overlay;
            overlayCanvas.opacity = OVROverlayCanvas.DrawMode.Transparent;
            overlayCanvas.shape = OVROverlayCanvas.CanvasShape.Flat;
            overlayCanvas.maxTextureSize = 2048;

            AddPanelLine(canvas.transform, "Canvas has OVROverlayCanvas for sharper headset rendering.");
            AddPanelLine(canvas.transform, "The corner handle resizes the panel surface.");
            AddButton(canvas.transform, "OverlayTargetButton", "Overlay Action", new Color(0.08f, 0.52f, 0.34f, 1f));

            WorldSpacePanelDragHandle dragHandle = FindHeader(canvas).gameObject.AddComponent<WorldSpacePanelDragHandle>();
            dragHandle.SetTarget(root.transform);
            dragHandle.SetEventCamera(camera);

            RectTransform resizeHandle = CreateResizeHandle(canvas.transform);
            WorldSpacePanelResizeHandle resize = resizeHandle.gameObject.AddComponent<WorldSpacePanelResizeHandle>();
            resize.SetTarget(canvas.GetComponent<RectTransform>());
        }

        private static GameObject CreatePanelRoot(Transform parent, string name, Vector3 position)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            root.transform.rotation = Quaternion.identity;
            return root;
        }

        private static Canvas CreatePanelCanvas(Transform root, Camera camera, string title, string subtitle, Color bodyColor, Color headerColor)
        {
            GameObject canvasObject = new GameObject("CanvasRoot", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(root, false);
            canvasObject.transform.localScale = PanelScale;

            RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
            canvasRect.sizeDelta = PanelSize;

            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = camera;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 12f;
            scaler.referencePixelsPerUnit = 100f;

            PointableCanvas pointableCanvas = canvasObject.AddComponent<PointableCanvas>();
            pointableCanvas.InjectCanvas(canvas);

            RectTransform background = CreateRect(canvasRect, "Backplate", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            background.offsetMin = Vector2.zero;
            background.offsetMax = Vector2.zero;
            Image backgroundImage = background.gameObject.AddComponent<Image>();
            backgroundImage.color = bodyColor;

            RectTransform header = CreateRect(canvasRect, "DragHeader", new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f), Vector2.zero);
            header.sizeDelta = new Vector2(0f, 64f);
            Image headerImage = header.gameObject.AddComponent<Image>();
            headerImage.color = headerColor;

            TextMeshProUGUI titleText = CreateText(header, "Title", title, 28f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            RectTransform titleRect = titleText.GetComponent<RectTransform>();
            titleRect.offsetMin = new Vector2(24f, 18f);
            titleRect.offsetMax = new Vector2(-24f, -8f);

            TextMeshProUGUI subtitleText = CreateText(canvasRect, "Subtitle", subtitle, 16f, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            RectTransform subtitleRect = subtitleText.GetComponent<RectTransform>();
            subtitleRect.anchorMin = new Vector2(0f, 1f);
            subtitleRect.anchorMax = new Vector2(1f, 1f);
            subtitleRect.pivot = new Vector2(0.5f, 1f);
            subtitleRect.offsetMin = new Vector2(26f, -122f);
            subtitleRect.offsetMax = new Vector2(-26f, -80f);

            return canvas;
        }

        private static RectTransform FindHeader(Canvas canvas)
        {
            return canvas.transform.Find("DragHeader").GetComponent<RectTransform>();
        }

        private static void AddPanelLine(Transform canvasTransform, string text)
        {
            int index = 0;
            foreach (Transform child in canvasTransform)
            {
                if (child.name.StartsWith("Line"))
                {
                    index++;
                }
            }

            RectTransform line = CreateRect(canvasTransform, "Line" + index, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -142f - index * 36f));
            line.sizeDelta = new Vector2(-52f, 28f);

            TextMeshProUGUI tmp = line.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = 15f;
            tmp.color = new Color(0.86f, 0.90f, 0.94f, 1f);
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.raycastTarget = false;
        }

        private static void AddButton(Transform canvasTransform, string name, string label, Color color)
        {
            RectTransform buttonRect = CreateRect(canvasTransform, name, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(26f, 28f));
            buttonRect.sizeDelta = new Vector2(180f, 48f);

            Image image = buttonRect.gameObject.AddComponent<Image>();
            image.color = color;

            Button button = buttonRect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;

            TextMeshProUGUI labelText = CreateText(buttonRect, "Label", label, 17f, FontStyles.Bold, TextAlignmentOptions.Center);
            labelText.color = Color.white;
        }

        private static RectTransform CreateResizeHandle(Transform canvasTransform)
        {
            RectTransform handle = CreateRect(canvasTransform, "ResizeCorner", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-22f, 22f));
            handle.sizeDelta = new Vector2(42f, 42f);

            Image image = handle.gameObject.AddComponent<Image>();
            image.color = new Color(0.88f, 0.96f, 0.90f, 0.92f);

            return handle;
        }

        private static TextMeshProUGUI CreateText(Transform parent, string name, string text, float fontSize, FontStyles style, TextAlignmentOptions alignment)
        {
            RectTransform rect = CreateRect(parent, name, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            TextMeshProUGUI tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = Color.white;
            tmp.alignment = alignment;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static RectTransform CreateRect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.transform.SetParent(parent, false);

            RectTransform rect = gameObject.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = Vector2.zero;

            return rect;
        }
    }
}
