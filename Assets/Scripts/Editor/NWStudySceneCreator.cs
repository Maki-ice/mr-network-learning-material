using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TMPro;
using System.IO;

namespace TryAR.Editor
{
    /// <summary>
    /// NWStudyシーンを自動生成するエディタ拡張。
    /// メニュー「TryAR > Create NWStudy Scene」で実行。
    /// </summary>
    public class NWStudySceneCreator : EditorWindow
    {
        [MenuItem("TryAR/Create NWStudy Scene")]
        public static void CreateNWStudyScene()
        {
            string scenePath = "Assets/Scenes/NWStudyScene.unity";

            // 既存のシーンがあるか確認
            if (File.Exists(scenePath))
            {
                if (!EditorUtility.DisplayDialog(
                    "シーンが既に存在します",
                    "NWStudyScene.unityは既に存在します。上書きしますか？",
                    "上書き", "キャンセル"))
                {
                    return;
                }
            }

            // 新しいシーンを作成
            Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // メインカメラを作成（OVRCameraRigを手動で配置するためのプレースホルダー）
            CreateMainCamera();

            // 環境ライトを追加
            CreateLighting();

            // DeviceLearningManagerを作成
            CreateDeviceLearningManager();

            // DeviceInfoOverlayを作成
            CreateDeviceInfoOverlay();

            // NWStudySceneControllerを作成
            CreateSceneController();

            // デバイスプレースホルダーを作成
            CreateDevicePlaceholders();

            // 戻るボタンUIを作成
            CreateBackButtonUI();

            // シーンを保存
            EditorSceneManager.SaveScene(newScene, scenePath);

            // Build Settingsに追加
            AddSceneToBuildSettings(scenePath);

            Debug.Log("[NWStudySceneCreator] NWStudyScene created successfully!");
            EditorUtility.DisplayDialog(
                "シーン作成完了",
                "NWStudyScene.unityを作成しました。\n\n次のステップ:\n1. OVRCameraRigを配置してください\n2. 3Dモデル(Router/ONU/SC/PC)をDevicePlaceholdersの子に配置してください\n3. 各デバイスにNetworkDeviceIdentityコンポーネントを追加してください",
                "OK");
        }

        private static void CreateMainCamera()
        {
            // 基本的なカメラ（OVRCameraRigに置き換えることを想定）
            GameObject cameraObj = new GameObject("Main Camera");
            var camera = cameraObj.AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(0, 1.5f, -1);
            camera.clearFlags = CameraClearFlags.Skybox;
            cameraObj.AddComponent<AudioListener>();

            // プレースホルダーコメント用
            var placeholder = cameraObj.AddComponent<PlaceholderNote>();
            placeholder.note = "OVRCameraRigに置き換えてください（Building Block使用推奨）";
        }

        private static void CreateLighting()
        {
            // Directional Light
            GameObject lightObj = new GameObject("Directional Light");
            var light = lightObj.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = Color.white;
            light.intensity = 1f;
            light.transform.rotation = Quaternion.Euler(50, -30, 0);
        }

        private static void CreateDeviceLearningManager()
        {
            GameObject managerObj = new GameObject("DeviceLearningManager");
            managerObj.AddComponent<TryAR.ExerciseManage.DeviceLearningManager>();
        }

        private static void CreateDeviceInfoOverlay()
        {
            // World Space Canvas
            GameObject canvasObj = new GameObject("DeviceInfoOverlay");
            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            var canvasScaler = canvasObj.AddComponent<UnityEngine.UI.CanvasScaler>();
            canvasScaler.dynamicPixelsPerUnit = 100f;

            canvasObj.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            var overlay = canvasObj.AddComponent<TryAR.UI.DeviceInfoOverlay>();

            // サイズを設定
            var rectTransform = canvas.GetComponent<RectTransform>();
            rectTransform.sizeDelta = new Vector2(400, 300);
            rectTransform.localScale = Vector3.one * 0.002f;
            rectTransform.position = new Vector3(0, 1.5f, 0.5f);

            // パネル作成
            GameObject panelObj = new GameObject("Panel");
            panelObj.transform.SetParent(canvasObj.transform, false);
            var panelRect = panelObj.AddComponent<RectTransform>();
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;

            var panelImage = panelObj.AddComponent<UnityEngine.UI.Image>();
            panelImage.color = new Color(0.1f, 0.1f, 0.15f, 0.9f);

            // タイトルテキスト
            CreateTextElement(panelObj.transform, "TitleText", "デバイス名", 
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -20), new Vector2(-20, -60), 36);

            // 説明テキスト
            CreateTextElement(panelObj.transform, "DescriptionText", "デバイスの説明がここに表示されます。",
                new Vector2(0, 0.3f), new Vector2(1, 0.8f), new Vector2(20, 0), new Vector2(-20, 0), 20);

            // ポート情報テキスト
            CreateTextElement(panelObj.transform, "PortInfoText", "【接続ポート】\n• ポート情報",
                new Vector2(0, 0), new Vector2(1, 0.3f), new Vector2(20, 10), new Vector2(-20, 0), 18);

            // パネルを非表示で開始するためSerializedFieldを設定（手動で接続が必要）
            Debug.Log("[NWStudySceneCreator] DeviceInfoOverlay created - please connect the text references in Inspector");
        }

        private static void CreateTextElement(Transform parent, string name, string defaultText,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, int fontSize)
        {
            GameObject textObj = new GameObject(name);
            textObj.transform.SetParent(parent, false);

            var rectTransform = textObj.AddComponent<RectTransform>();
            rectTransform.anchorMin = anchorMin;
            rectTransform.anchorMax = anchorMax;
            rectTransform.offsetMin = offsetMin;
            rectTransform.offsetMax = offsetMax;

            var text = textObj.AddComponent<TextMeshProUGUI>();
            text.text = defaultText;
            text.fontSize = fontSize;
            text.color = Color.white;
            text.alignment = TextAlignmentOptions.TopLeft;
        }

        private static void CreateSceneController()
        {
            GameObject controllerObj = new GameObject("NWStudySceneController");
            controllerObj.AddComponent<TryAR.UI.NWStudySceneController>();
        }

        private static void CreateDevicePlaceholders()
        {
            // デバイス配置用の親オブジェクト
            GameObject devicesParent = new GameObject("DevicePlaceholders");
            devicesParent.transform.position = new Vector3(0, 1f, 1f);

            string[] deviceNames = { "SC_Placeholder", "ONU_Placeholder", "Router_Placeholder", "PC_Placeholder" };
            float[] xPositions = { -0.6f, -0.2f, 0.2f, 0.6f };

            for (int i = 0; i < deviceNames.Length; i++)
            {
                GameObject placeholder = GameObject.CreatePrimitive(PrimitiveType.Cube);
                placeholder.name = deviceNames[i];
                placeholder.transform.SetParent(devicesParent.transform);
                placeholder.transform.localPosition = new Vector3(xPositions[i], 0, 0);
                placeholder.transform.localScale = Vector3.one * 0.15f;

                // 色を設定（識別用）
                var renderer = placeholder.GetComponent<Renderer>();
                Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.color = Color.HSVToRGB((float)i / deviceNames.Length, 0.7f, 0.8f);
                renderer.material = mat;

                // プレースホルダーノートを追加
                var note = placeholder.AddComponent<PlaceholderNote>();
                note.note = $"実際の3Dモデルに置き換えてください。NetworkDeviceIdentityコンポーネントを追加してください。";
            }
        }

        private static void CreateBackButtonUI()
        {
            // Screen Space UI Canvas for Back Button
            GameObject canvasObj = new GameObject("BackButtonCanvas");
            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            canvasObj.AddComponent<UnityEngine.UI.CanvasScaler>();
            canvasObj.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            var rectTransform = canvas.GetComponent<RectTransform>();
            rectTransform.sizeDelta = new Vector2(200, 60);
            rectTransform.localScale = Vector3.one * 0.002f;
            rectTransform.position = new Vector3(-0.3f, 1.2f, 0.5f);

            // ボタン作成
            GameObject buttonObj = new GameObject("BackButton");
            buttonObj.transform.SetParent(canvasObj.transform, false);

            var buttonRect = buttonObj.AddComponent<RectTransform>();
            buttonRect.anchorMin = Vector2.zero;
            buttonRect.anchorMax = Vector2.one;
            buttonRect.offsetMin = Vector2.zero;
            buttonRect.offsetMax = Vector2.zero;

            var buttonImage = buttonObj.AddComponent<UnityEngine.UI.Image>();
            buttonImage.color = new Color(0.2f, 0.4f, 0.8f, 1f);

            var button = buttonObj.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = buttonImage;

            // ボタンテキスト
            GameObject textObj = new GameObject("Text");
            textObj.transform.SetParent(buttonObj.transform, false);

            var textRect = textObj.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(10, 5);
            textRect.offsetMax = new Vector2(-10, -5);

            var buttonText = textObj.AddComponent<TextMeshProUGUI>();
            buttonText.text = "戻る";
            buttonText.fontSize = 24;
            buttonText.color = Color.white;
            buttonText.alignment = TextAlignmentOptions.Center;

            Debug.Log("[NWStudySceneCreator] BackButtonCanvas created - please connect to NWStudySceneController");
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            var scenes = EditorBuildSettings.scenes;
            
            // すでに含まれているか確認
            foreach (var scene in scenes)
            {
                if (scene.path == scenePath)
                {
                    Debug.Log("[NWStudySceneCreator] Scene already in Build Settings");
                    return;
                }
            }

            // 新しいシーンを追加
            var newScenes = new EditorBuildSettingsScene[scenes.Length + 1];
            for (int i = 0; i < scenes.Length; i++)
            {
                newScenes[i] = scenes[i];
            }
            newScenes[scenes.Length] = new EditorBuildSettingsScene(scenePath, true);
            EditorBuildSettings.scenes = newScenes;

            Debug.Log("[NWStudySceneCreator] Added NWStudyScene to Build Settings");
        }
    }

    /// <summary>
    /// プレースホルダーオブジェクトにノートを追加するためのシンプルなコンポーネント
    /// </summary>
    public class PlaceholderNote : MonoBehaviour
    {
        [TextArea(3, 10)]
        public string note = "";
    }
}
