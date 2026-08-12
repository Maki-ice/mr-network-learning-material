#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using TryAR.ExerciseManage;
using TryAR.Tutorial;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TryAR.EditorTools
{
    public static class TutorialSceneBuilder
    {
        private const string MenuPath = "Tools/TryAR/Tutorial/Build Tutorial Assets And Scenes";
        private const string TutorialScenePath = "Assets/Scenes/TutorialScene.unity";
        private const string RecordingScenePath = "Assets/Scenes/RecordingScene.unity";
        private const string GhostHandPrefabPath = "Assets/Prefabs/Tutorial/GhostHandGuide.prefab";
        private const string GhostHandMaterialPath = "Assets/Materials/Tutorial/GhostHandMaterial.mat";
        private const string HandGuideFolder = "Assets/StreamingAssets/HandGuides";

        [MenuItem(MenuPath)]
        public static void BuildAll()
        {
            EnsureFolders();
            Material ghostMaterial = CreateGhostHandMaterial();
            GameObject ghostPrefab = CreateGhostHandPrefab(ghostMaterial);
            CreateSampleGuides();
            CreateTutorialScene(ghostPrefab, ghostMaterial);
            CreateRecordingScene(ghostMaterial);
            UpdateBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[TutorialSceneBuilder] Tutorial assets and scenes were generated.");
        }

        private static void EnsureFolders()
        {
            CreateFolder("Assets", "Prefabs");
            CreateFolder("Assets/Prefabs", "Tutorial");
            CreateFolder("Assets", "Materials");
            CreateFolder("Assets/Materials", "Tutorial");
            CreateFolder("Assets", "StreamingAssets");
            CreateFolder("Assets/StreamingAssets", "HandGuides");
        }

        private static void CreateFolder(string parent, string child)
        {
            string path = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }

        private static Material CreateGhostHandMaterial()
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(GhostHandMaterialPath);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                {
                    shader = Shader.Find("Standard");
                }

                material = new Material(shader)
                {
                    name = "GhostHandMaterial"
                };
                AssetDatabase.CreateAsset(material, GhostHandMaterialPath);
            }

            Color ghostColor = new Color(0.15f, 0.85f, 1f, 0.35f);
            material.color = ghostColor;
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", ghostColor);
            }

            if (material.HasProperty("_Surface"))
            {
                material.SetFloat("_Surface", 1f);
            }

            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static GameObject CreateGhostHandPrefab(Material ghostMaterial)
        {
            GameObject root = new GameObject("GhostHandGuide");
            GhostHandPlayer player = root.AddComponent<GhostHandPlayer>();

            Transform wrist = CreateMarker(root.transform, "GhostWrist", new Vector3(0f, 0f, 0f), 0.05f, ghostMaterial);
            Transform thumb = CreateMarker(root.transform, "GhostThumbTip", new Vector3(0.04f, -0.04f, 0.02f), 0.03f, ghostMaterial);
            Transform index = CreateMarker(root.transform, "GhostIndexTip", new Vector3(0.07f, 0.03f, 0.02f), 0.03f, ghostMaterial);
            LineRenderer thumbLine = CreateLine(root.transform, "GhostThumbLine", wrist.position, thumb.position, ghostMaterial);
            LineRenderer indexLine = CreateLine(root.transform, "GhostIndexLine", wrist.position, index.position, ghostMaterial);

            SerializedObject serializedPlayer = new SerializedObject(player);
            serializedPlayer.FindProperty("_wristMarker").objectReferenceValue = wrist;
            serializedPlayer.FindProperty("_thumbTipMarker").objectReferenceValue = thumb;
            serializedPlayer.FindProperty("_indexTipMarker").objectReferenceValue = index;
            serializedPlayer.FindProperty("_thumbLine").objectReferenceValue = thumbLine;
            serializedPlayer.FindProperty("_indexLine").objectReferenceValue = indexLine;
            serializedPlayer.FindProperty("_ghostMaterial").objectReferenceValue = ghostMaterial;
            serializedPlayer.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, GhostHandPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static Transform CreateMarker(Transform parent, string name, Vector3 localPosition, float scale, Material material)
        {
            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            marker.name = name;
            marker.transform.SetParent(parent, false);
            marker.transform.localPosition = localPosition;
            marker.transform.localScale = Vector3.one * scale;

            Collider collider = marker.GetComponent<Collider>();
            if (collider != null)
            {
                Object.DestroyImmediate(collider);
            }

            marker.GetComponent<Renderer>().sharedMaterial = material;
            return marker.transform;
        }

        private static LineRenderer CreateLine(Transform parent, string name, Vector3 start, Vector3 end, Material material)
        {
            GameObject lineObject = new GameObject(name);
            lineObject.transform.SetParent(parent, false);
            LineRenderer line = lineObject.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.startWidth = 0.012f;
            line.endWidth = 0.012f;
            line.material = material;
            line.startColor = material.color;
            line.endColor = material.color;
            line.SetPosition(0, start);
            line.SetPosition(1, end);
            return line;
        }

        private static void CreateSampleGuides()
        {
            WriteGuide("grab_object", "TutorialBox", new[]
            {
                Frame(0.0f, new Vector3(-0.18f, 0.18f, -0.18f), Quaternion.identity, new Vector3(-0.14f, 0.13f, -0.16f), new Vector3(-0.09f, 0.16f, -0.16f)),
                Frame(0.8f, new Vector3(-0.05f, 0.11f, -0.05f), Quaternion.Euler(0f, 15f, 0f), new Vector3(-0.02f, 0.08f, -0.03f), new Vector3(0.04f, 0.1f, -0.03f)),
                Frame(1.5f, new Vector3(0.0f, 0.08f, 0.0f), Quaternion.Euler(0f, 25f, 0f), new Vector3(0.02f, 0.05f, 0.01f), new Vector3(0.05f, 0.07f, 0.01f))
            });

            WriteGuide("place_object", "PlaceTarget", new[]
            {
                Frame(0.0f, new Vector3(-0.25f, 0.18f, -0.25f), Quaternion.identity, new Vector3(-0.2f, 0.13f, -0.22f), new Vector3(-0.16f, 0.16f, -0.22f)),
                Frame(0.9f, new Vector3(-0.06f, 0.12f, -0.08f), Quaternion.Euler(0f, 20f, 0f), new Vector3(-0.02f, 0.08f, -0.05f), new Vector3(0.03f, 0.1f, -0.05f)),
                Frame(1.6f, new Vector3(0.0f, 0.07f, 0.0f), Quaternion.Euler(0f, 35f, 0f), new Vector3(0.03f, 0.05f, 0.02f), new Vector3(0.06f, 0.07f, 0.02f))
            });

            WriteGuide("connect_cable", "PortTarget", new[]
            {
                Frame(0.0f, new Vector3(-0.2f, 0.12f, -0.18f), Quaternion.identity, new Vector3(-0.16f, 0.08f, -0.15f), new Vector3(-0.11f, 0.11f, -0.15f)),
                Frame(0.8f, new Vector3(-0.04f, 0.08f, -0.06f), Quaternion.Euler(0f, 30f, 0f), new Vector3(-0.01f, 0.05f, -0.03f), new Vector3(0.04f, 0.07f, -0.03f)),
                Frame(1.4f, new Vector3(0.0f, 0.04f, 0.0f), Quaternion.Euler(0f, 45f, 0f), new Vector3(0.02f, 0.02f, 0.01f), new Vector3(0.05f, 0.04f, 0.01f))
            });
        }

        private static void WriteGuide(string guideId, string referencePoint, HandGuideFrame[] frames)
        {
            var data = new HandGuideData
            {
                guideId = guideId,
                referencePoint = referencePoint,
                fps = 30,
                hand = "right",
                coordinateType = "local",
                frames = frames
            };

            string path = $"{HandGuideFolder}/{guideId}.json";
            File.WriteAllText(path, JsonUtility.ToJson(data, true));
            AssetDatabase.ImportAsset(path);
        }

        private static HandGuideFrame Frame(float time, Vector3 wrist, Quaternion rotation, Vector3 thumb, Vector3 index)
        {
            return new HandGuideFrame
            {
                time = time,
                wristPosition = HandGuideVectorUtility.FromVector3(wrist),
                wristRotation = HandGuideVectorUtility.FromQuaternion(rotation),
                thumbTipPosition = HandGuideVectorUtility.FromVector3(thumb),
                indexTipPosition = HandGuideVectorUtility.FromVector3(index)
            };
        }

        private static void CreateTutorialScene(GameObject ghostPrefab, Material ghostMaterial)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupCameraAndLight();

            GameObject managerObject = new GameObject("TutorialManager");
            TutorialManager manager = managerObject.AddComponent<TutorialManager>();

            GameObject box = CreateBox("TutorialBox", new Vector3(-0.35f, 1.05f, 1.1f), new Vector3(0.18f, 0.18f, 0.18f), Color.white);
            GameObject placeTarget = CreateBox("PlaceTarget", new Vector3(0.25f, 1.03f, 1.1f), new Vector3(0.28f, 0.03f, 0.28f), new Color(0.2f, 1f, 0.35f, 0.55f));
            GameObject portTarget = CreateBox("PortTarget", new Vector3(0.42f, 1.15f, 1.1f), new Vector3(0.12f, 0.12f, 0.04f), new Color(1f, 0.85f, 0.2f, 0.75f));

            GameObject ghostInstance = PrefabUtility.InstantiatePrefab(ghostPrefab) as GameObject;
            ghostInstance.name = "GhostHandGuide";
            GhostHandPlayer ghostPlayer = ghostInstance.GetComponent<GhostHandPlayer>();
            ghostPlayer.RegisterReferencePoint("TutorialBox", box.transform);
            ghostPlayer.RegisterReferencePoint("PlaceTarget", placeTarget.transform);
            ghostPlayer.RegisterReferencePoint("PortTarget", portTarget.transform);

            Canvas canvas = CreateWorldCanvas("TutorialCanvas", new Vector3(0f, 1.62f, 0.95f), new Vector2(900f, 520f));
            TextMeshProUGUI instructionText = CreateText(canvas.transform, "InstructionText", new Vector2(0f, 140f), new Vector2(820f, 120f), "手を前に出してください", 44, TextAlignmentOptions.Center);
            TextMeshProUGUI statusText = CreateText(canvas.transform, "StatusText", new Vector2(0f, 58f), new Vector2(820f, 60f), "", 30, TextAlignmentOptions.Center);

            Transform buttons = CreatePanel(canvas.transform, "TutorialActionButtons", new Vector2(0f, -105f), new Vector2(820f, 220f));
            AddButton(buttons, "HandDetectedButton", "手を検出", new Vector2(-300f, 52f), manager.OnHandDetected);
            AddButton(buttons, "TutorialVirtualButton", "ボタン", new Vector2(-100f, 52f), manager.OnButtonPressed);
            AddButton(buttons, "ObjectGrabbedButton", "箱をつかむ", new Vector2(100f, 52f), manager.OnObjectGrabbed);
            AddButton(buttons, "ObjectPlacedButton", "箱を置く", new Vector2(300f, 52f), manager.OnObjectPlaced);
            AddButton(buttons, "CableConnectedButton", "接続完了", new Vector2(0f, -60f), manager.OnCableConnected);

            SerializedObject serializedManager = new SerializedObject(manager);
            serializedManager.FindProperty("_instructionText").objectReferenceValue = instructionText;
            serializedManager.FindProperty("_statusText").objectReferenceValue = statusText;
            serializedManager.FindProperty("_ghostHandPlayer").objectReferenceValue = ghostPlayer;
            serializedManager.FindProperty("_fallbackExerciseSceneName").stringValue = "ExerciseScene4";
            serializedManager.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, TutorialScenePath);
        }

        private static void CreateRecordingScene(Material ghostMaterial)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupCameraAndLight();

            GameObject recorderObject = new GameObject("HandGuideRecorder");
            HandGuideRecorder recorder = recorderObject.AddComponent<HandGuideRecorder>();

            GameObject reference = CreateBox("TutorialBox", new Vector3(0f, 1.0f, 1.1f), new Vector3(0.18f, 0.18f, 0.18f), Color.white);
            Transform wrist = CreateMarker(recorderObject.transform, "RecordedWrist", new Vector3(-0.2f, 1.25f, 1.0f), 0.05f, ghostMaterial);
            Transform thumb = CreateMarker(recorderObject.transform, "RecordedThumbTip", new Vector3(-0.15f, 1.19f, 1.03f), 0.03f, ghostMaterial);
            Transform index = CreateMarker(recorderObject.transform, "RecordedIndexTip", new Vector3(-0.09f, 1.22f, 1.03f), 0.03f, ghostMaterial);
            recorder.Configure("grab_object", "TutorialBox", wrist, thumb, index, reference.transform, 30, "right", "local");

            Canvas canvas = CreateWorldCanvas("RecordingCanvas", new Vector3(0f, 1.62f, 0.95f), new Vector2(900f, 420f));
            CreateText(canvas.transform, "RecordingInstructionText", new Vector2(0f, 110f), new Vector2(820f, 100f), "HandGuideRecorder", 44, TextAlignmentOptions.Center);
            Transform buttons = CreatePanel(canvas.transform, "RecordingActionButtons", new Vector2(0f, -50f), new Vector2(820f, 160f));
            AddButton(buttons, "StartRecordingButton", "録画開始", new Vector2(-160f, 0f), recorder.BeginRecording);
            AddButton(buttons, "StopSaveButton", "保存", new Vector2(160f, 0f), recorder.StopRecordingAndSave);

            EditorSceneManager.SaveScene(scene, RecordingScenePath);
        }

        private static void SetupCameraAndLight()
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.transform.SetPositionAndRotation(new Vector3(0f, 1.45f, -1.25f), Quaternion.Euler(0f, 0f, 0f));

            GameObject lightObject = new GameObject("Directional Light");
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            GameObject eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<StandaloneInputModule>();
        }

        private static Canvas CreateWorldCanvas(string name, Vector3 position, Vector2 size)
        {
            GameObject canvasObject = new GameObject(name);
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = Camera.main;
            canvasObject.AddComponent<CanvasScaler>();
            canvasObject.AddComponent<GraphicRaycaster>();
            RectTransform rectTransform = canvas.GetComponent<RectTransform>();
            rectTransform.sizeDelta = size;
            rectTransform.localScale = Vector3.one * 0.0015f;
            rectTransform.position = position;
            return canvas;
        }

        private static Transform CreatePanel(Transform parent, string name, Vector2 anchoredPosition, Vector2 size)
        {
            GameObject panel = new GameObject(name);
            panel.transform.SetParent(parent, false);
            RectTransform rectTransform = panel.AddComponent<RectTransform>();
            rectTransform.anchoredPosition = anchoredPosition;
            rectTransform.sizeDelta = size;
            return panel.transform;
        }

        private static TextMeshProUGUI CreateText(Transform parent, string name, Vector2 anchoredPosition, Vector2 size, string value, float fontSize, TextAlignmentOptions alignment)
        {
            GameObject textObject = new GameObject(name);
            textObject.transform.SetParent(parent, false);
            TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = Color.white;
            RectTransform rectTransform = text.GetComponent<RectTransform>();
            rectTransform.anchoredPosition = anchoredPosition;
            rectTransform.sizeDelta = size;
            return text;
        }

        private static Button AddButton(Transform parent, string name, string label, Vector2 anchoredPosition, UnityEngine.Events.UnityAction action)
        {
            GameObject buttonObject = new GameObject(name);
            buttonObject.transform.SetParent(parent, false);
            Image image = buttonObject.AddComponent<Image>();
            image.color = new Color(0.1f, 0.16f, 0.22f, 0.9f);
            Button button = buttonObject.AddComponent<Button>();
            RectTransform buttonRect = button.GetComponent<RectTransform>();
            buttonRect.anchoredPosition = anchoredPosition;
            buttonRect.sizeDelta = new Vector2(170f, 72f);

            TextMeshProUGUI text = CreateText(buttonObject.transform, "Label", Vector2.zero, new Vector2(160f, 60f), label, 26, TextAlignmentOptions.Center);
            text.raycastTarget = false;

            UnityEventTools.AddPersistentListener(button.onClick, action);
            return button;
        }

        private static GameObject CreateBox(string name, Vector3 position, Vector3 scale, Color color)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.position = position;
            box.transform.localScale = scale;
            Material material = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            material.color = color;
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            box.GetComponent<Renderer>().sharedMaterial = material;
            return box;
        }

        private static void UpdateBuildSettings()
        {
            List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
            RemoveExisting(scenes, TutorialScenePath);
            RemoveExisting(scenes, RecordingScenePath);

            EnsureSceneEnabled(scenes, "Assets/Scenes/StartScene.unity");
            EnsureSceneEnabled(scenes, "Assets/Scenes/NWStudyScene.unity");

            var tutorialScene = new EditorBuildSettingsScene(TutorialScenePath, true);
            int insertAfterMenuIndex = scenes.FindIndex(scene => scene.path == "Assets/Scenes/NWStudyScene.unity");
            if (insertAfterMenuIndex >= 0)
            {
                scenes.Insert(insertAfterMenuIndex + 1, tutorialScene);
            }
            else
            {
                int firstEnabledExerciseIndex = scenes.FindIndex(scene => scene.enabled && scene.path.Contains("ExerciseScene"));
                if (firstEnabledExerciseIndex >= 0)
                {
                    scenes.Insert(firstEnabledExerciseIndex, tutorialScene);
                }
                else
                {
                    scenes.Add(tutorialScene);
                }
            }

            scenes.Add(new EditorBuildSettingsScene(RecordingScenePath, false));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void EnsureSceneEnabled(List<EditorBuildSettingsScene> scenes, string path)
        {
            int index = scenes.FindIndex(scene => scene.path == path);
            if (index >= 0)
            {
                scenes[index] = new EditorBuildSettingsScene(path, true);
                return;
            }

            scenes.Add(new EditorBuildSettingsScene(path, true));
        }

        private static void RemoveExisting(List<EditorBuildSettingsScene> scenes, string path)
        {
            scenes.RemoveAll(scene => scene.path == path);
        }
    }
}
#endif
