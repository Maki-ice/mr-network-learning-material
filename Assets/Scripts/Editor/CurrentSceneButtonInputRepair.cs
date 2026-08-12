#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using Oculus.Interaction;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TryAR.EditorTools
{
    public static class CurrentSceneButtonInputRepair
    {
        [MenuItem("Tools/TryAR/UI/Fix Current Scene Button Input")]
        public static void FixCurrentSceneButtonInput()
        {
            Scene scene = SceneManager.GetActiveScene();
            int disabledInputModules = FixEventSystems(scene);
            int enabledControllers = EnableRequiredControllers(scene);
            int disabledThemeManagers = DisableEmptyThemeManagers(scene);
            int boundButtons = FixExercisePanelButtons(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log(
                $"[CurrentSceneButtonInputRepair] Fixed '{scene.name}'. " +
                $"Disabled input modules: {disabledInputModules}, enabled controllers: {enabledControllers}, " +
                $"empty UIThemeManagers: {disabledThemeManagers}, bound buttons: {boundButtons}.");
        }

        [MenuItem("Tools/TryAR/UI/Fix All Exercise Scenes")]
        public static void FixAllExerciseScenes()
        {
            string[] scenePaths = new string[]
            {
                "Assets/Scenes/ExerciseScene1.unity",
                "Assets/Scenes/ExerciseScene2.unity",
                "Assets/Scenes/ExerciseScene3.unity",
                "Assets/Scenes/ExerciseScene4.unity"
            };

            string originalScenePath = SceneManager.GetActiveScene().path;

            foreach (var path in scenePaths)
            {
                Debug.Log($"[CurrentSceneButtonInputRepair] Opening scene: {path}");
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                
                int disabledInputModules = FixEventSystems(scene);
                int enabledControllers = EnableRequiredControllers(scene);
                int disabledThemeManagers = DisableEmptyThemeManagers(scene);
                int boundButtons = FixExercisePanelButtons(scene);

                // ExerciseScene4 の場合は ValidationSupportSceneSetup のセットアップも同時に行う
                if (path.Contains("ExerciseScene4"))
                {
                    Debug.Log("[CurrentSceneButtonInputRepair] Running ValidationSupportSceneSetup.Setup() on ExerciseScene4...");
                    ValidationSupportSceneSetup.Setup();
                }

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                
                Debug.Log(
                    $"[CurrentSceneButtonInputRepair] Processed '{scene.name}'. " +
                    $"Disabled input modules: {disabledInputModules}, enabled controllers: {enabledControllers}, " +
                    $"empty UIThemeManagers: {disabledThemeManagers}, bound buttons: {boundButtons}.");
            }

            // 元のシーンに戻る
            if (!string.IsNullOrEmpty(originalScenePath) && originalScenePath != SceneManager.GetActiveScene().path)
            {
                EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            
            Debug.Log("[CurrentSceneButtonInputRepair] Completed fixing all exercise scenes.");
        }

        [MenuItem("Tools/TryAR/UI/Log Current Input Module")]
        public static void LogCurrentInputModule()
        {
            EventSystem eventSystem = EventSystem.current ?? UnityEngine.Object.FindFirstObjectByType<EventSystem>();
            string moduleName = eventSystem != null && eventSystem.currentInputModule != null
                ? eventSystem.currentInputModule.GetType().FullName
                : "<none>";

            Debug.Log($"[CurrentSceneButtonInputRepair] EventSystem.currentInputModule = {moduleName}");
        }

        private static int FixEventSystems(Scene scene)
        {
            int changed = 0;
            var allEventSystems = FindSceneComponents<EventSystem>(scene);
            if (allEventSystems.Length == 0)
            {
                return 0;
            }

            // Use the first one as main
            EventSystem mainEventSystem = allEventSystems[0];

            // Disable any extra EventSystems to prevent duplicate PointableCanvasModule exceptions
            for (int i = 1; i < allEventSystems.Length; i++)
            {
                EventSystem extraEventSystem = allEventSystems[i];
                if (extraEventSystem.gameObject.activeSelf)
                {
                    Undo.RecordObject(extraEventSystem.gameObject, "Disable Extra EventSystem");
                    extraEventSystem.gameObject.SetActive(false);
                    EditorUtility.SetDirty(extraEventSystem.gameObject);
                    changed++;
                    Debug.Log($"[CurrentSceneButtonInputRepair] Disabled extra EventSystem: {extraEventSystem.gameObject.name}");
                }
            }

            PointableCanvasModule pointableCanvasModule = mainEventSystem.GetComponent<PointableCanvasModule>();
            if (pointableCanvasModule == null)
            {
                pointableCanvasModule = Undo.AddComponent<PointableCanvasModule>(mainEventSystem.gameObject);
                pointableCanvasModule.ExclusiveMode = false;
                changed++;
            }
            else if (pointableCanvasModule.ExclusiveMode)
            {
                Undo.RecordObject(pointableCanvasModule, "Fix Current Scene Button Input");
                pointableCanvasModule.ExclusiveMode = false;
                EditorUtility.SetDirty(pointableCanvasModule);
                changed++;
            }

            // Prevent input module conflicts by disabling InputSystemUIInputModule if StandaloneInputModule is present
            BaseInputModule standaloneModule = mainEventSystem.GetComponent("StandaloneInputModule") as BaseInputModule;
            BaseInputModule inputSystemModule = mainEventSystem.GetComponent("InputSystemUIInputModule") as BaseInputModule;

            if (standaloneModule != null)
            {
                if (!standaloneModule.enabled)
                {
                    Undo.RecordObject(standaloneModule, "Fix Current Scene Button Input");
                    standaloneModule.enabled = true;
                    EditorUtility.SetDirty(standaloneModule);
                    changed++;
                    Debug.Log($"[CurrentSceneButtonInputRepair] Enabled StandaloneInputModule on {mainEventSystem.gameObject.name} for mouse debugging.");
                }

                if (inputSystemModule != null && inputSystemModule.enabled)
                {
                    Undo.RecordObject(inputSystemModule, "Fix Current Scene Button Input");
                    inputSystemModule.enabled = false;
                    EditorUtility.SetDirty(inputSystemModule);
                    changed++;
                    Debug.Log($"[CurrentSceneButtonInputRepair] Disabled InputSystemUIInputModule on {mainEventSystem.gameObject.name} to avoid conflict.");
                }
            }
            else if (inputSystemModule != null && !inputSystemModule.enabled)
            {
                Undo.RecordObject(inputSystemModule, "Fix Current Scene Button Input");
                inputSystemModule.enabled = true;
                EditorUtility.SetDirty(inputSystemModule);
                changed++;
                Debug.Log($"[CurrentSceneButtonInputRepair] Enabled InputSystemUIInputModule on {mainEventSystem.gameObject.name} for mouse debugging.");
            }

            return changed;
        }

        private static int EnableRequiredControllers(Scene scene)
        {
            int changed = 0;
            foreach (MonoBehaviour component in FindSceneComponents<MonoBehaviour>(scene))
            {
                if (component == null)
                {
                    continue;
                }

                string name = component.GetType().Name;
                if (name == "ExercisePanelController" || name == "TutorialModeController")
                {
                    if (!component.enabled)
                    {
                        Undo.RecordObject(component, "Fix Current Scene Button Input");
                        component.enabled = true;
                        EditorUtility.SetDirty(component);
                        changed++;
                        Debug.Log($"[CurrentSceneButtonInputRepair] Enabled controller {name} on {component.gameObject.name}");
                    }
                }
            }
            return changed;
        }

        private static int DisableEmptyThemeManagers(Scene scene)
        {
            int changed = 0;
            foreach (MonoBehaviour component in FindSceneComponents<MonoBehaviour>(scene))
            {
                if (component == null || component.GetType().Name != "UIThemeManager")
                {
                    continue;
                }

                SerializedObject serializedObject = new SerializedObject(component);
                SerializedProperty themes = serializedObject.FindProperty("_themes");
                if (themes == null || !themes.isArray || themes.arraySize > 0 || !component.enabled)
                {
                    continue;
                }

                Undo.RecordObject(component, "Fix Current Scene Button Input");
                component.enabled = false;
                EditorUtility.SetDirty(component);
                changed++;
            }

            return changed;
        }

        private static T[] FindSceneComponents<T>(Scene scene) where T : UnityEngine.Object
        {
            return UnityEngine.Object.FindObjectsByType<T>(
                    FindObjectsInactive.Include,
                    FindObjectsSortMode.None)
                .Where(component => IsInScene(component, scene))
                .ToArray();
        }

        private static bool IsInScene(UnityEngine.Object component, Scene scene)
        {
            if (component is Component sceneComponent)
            {
                return sceneComponent.gameObject.scene == scene;
            }

            return false;
        }

        private static int FixExercisePanelButtons(Scene scene)
        {
            int changed = 0;
            var controllers = FindSceneComponents<TryAR.ExerciseManage.ExercisePanelController>(scene);
            foreach (var controller in controllers)
            {
                if (controller == null) continue;

                Type type = controller.GetType();
                FieldInfo checkField = type.GetField("_checkButton", BindingFlags.NonPublic | BindingFlags.Instance);
                FieldInfo finishField = type.GetField("_finishButton", BindingFlags.NonPublic | BindingFlags.Instance);
                FieldInfo umlField = type.GetField("_generateUMLButton", BindingFlags.NonPublic | BindingFlags.Instance);

                Button checkButton = checkField?.GetValue(controller) as Button;
                Button finishButton = finishField?.GetValue(controller) as Button;
                Button umlButton = umlField?.GetValue(controller) as Button;

                if (checkButton != null)
                {
                    ReplacePersistentListener(checkButton, controller.OnCheckButtonClicked);
                    changed++;
                    Debug.Log($"[CurrentSceneButtonInputRepair] Bound OnCheckButtonClicked to {checkButton.name} in scene {scene.name}");
                }
                if (finishButton != null)
                {
                    ReplacePersistentListener(finishButton, controller.OnFinishButtonClicked);
                    changed++;
                    Debug.Log($"[CurrentSceneButtonInputRepair] Bound OnFinishButtonClicked to {finishButton.name} in scene {scene.name}");
                }
                if (umlButton != null)
                {
                    ReplacePersistentListener(umlButton, controller.RefreshDiagram);
                    changed++;
                    Debug.Log($"[CurrentSceneButtonInputRepair] Bound RefreshDiagram to {umlButton.name} in scene {scene.name}");
                }

                EditorUtility.SetDirty(controller);
            }
            return changed;
        }

        private static void ReplacePersistentListener(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button == null) return;

            Undo.RecordObject(button, "Fix Button Listener");

            for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            {
                UnityEventTools.RemovePersistentListener(button.onClick, i);
            }

            button.onClick.RemoveAllListeners();
            UnityEventTools.AddPersistentListener(button.onClick, action);
            EditorUtility.SetDirty(button);
        }
    }
}
#endif
