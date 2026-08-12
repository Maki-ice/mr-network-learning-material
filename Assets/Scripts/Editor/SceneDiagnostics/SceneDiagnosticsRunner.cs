using System;
using System.Collections.Generic;
using System.IO;
using TryAR.SceneDiagnostics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TryAR.Editor.SceneDiagnostics
{
    public class SceneDiagnosticsRunResult
    {
        public bool success;
        public string message = "";
        public string jsonPath = "";
        public string markdownPath = "";
        public SceneDiagnosticsReport report;
    }

    public static class SceneDiagnosticsRunner
    {
        public const string OutputDirectoryRelative = "docs/diagnostics/scene_diagnostics";
        public const string LatestJsonFileName = "scene-diagnostics-latest.json";
        public const string LatestMarkdownFileName = "scene-diagnostics-latest.md";
        public const string BaselineJsonFileName = "scene-diagnostics-baseline.json";

        public static SceneDiagnosticsRunResult RunAllBuildSettingsDiagnostics()
        {
            return Run(captureBaseline: false);
        }

        public static SceneDiagnosticsRunResult CaptureBaseline()
        {
            return Run(captureBaseline: true);
        }

        private static SceneDiagnosticsRunResult Run(bool captureBaseline)
        {
            SceneDiagnosticsRunResult result = new SceneDiagnosticsRunResult();

            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                result.message = "Scene Diagnostics cannot run while Unity is entering or running Play Mode.";
                Debug.LogWarning(result.message);
                return result;
            }

            List<string> dirtyScenes = GetDirtyScenePaths();
            if (dirtyScenes.Count > 0)
            {
                result.message = "Scene Diagnostics stopped because there are unsaved scene changes: "
                                 + string.Join(", ", dirtyScenes);
                Debug.LogWarning(result.message);
                return result;
            }

            SceneSetup[] originalSetup = EditorSceneManager.GetSceneManagerSetup();
            string activeScenePath = SceneManager.GetActiveScene().path;

            try
            {
                SceneDiagnosticsReport report = BuildReport(captureBaseline ? "baseline" : "latest");
                if (!captureBaseline)
                {
                    ApplyBaselineDiff(report);
                }

                UpdateSummary(report);
                WriteReport(report, captureBaseline, result);

                result.success = true;
                result.report = report;
                result.message = BuildResultMessage(report, captureBaseline, result);
                Debug.Log(result.message);
                return result;
            }
            finally
            {
                try
                {
                    if (CanRestoreSceneManagerSetup(originalSetup))
                    {
                        EditorSceneManager.RestoreSceneManagerSetup(originalSetup);
                        if (!string.IsNullOrEmpty(activeScenePath))
                        {
                            Scene activeScene = SceneManager.GetSceneByPath(activeScenePath);
                            if (activeScene.IsValid() && activeScene.isLoaded)
                            {
                                SceneManager.SetActiveScene(activeScene);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("Scene Diagnostics could not restore the previous scene setup: " + ex.Message);
                }
            }
        }

        /// <summary>
        /// Unityが復元可能なScene setupかを判定する。
        /// ロード済みSceneが存在し、activeなSceneが正確に1つある場合だけ復元する。
        /// </summary>
        internal static bool CanRestoreSceneManagerSetup(SceneSetup[] setup)
        {
            if (setup == null || setup.Length == 0)
            {
                return false;
            }

            bool hasLoadedScene = false;
            int activeLoadedSceneCount = 0;

            foreach (SceneSetup sceneSetup in setup)
            {
                if (!sceneSetup.isLoaded)
                {
                    continue;
                }

                hasLoadedScene = true;
                if (sceneSetup.isActive)
                {
                    activeLoadedSceneCount++;
                }
            }

            return global::TryAR.SceneDiagnostics.SceneDiagnosticsSceneSetupPolicy.CanRestore(
                hasLoadedScene,
                activeLoadedSceneCount);
        }

        private static SceneDiagnosticsReport BuildReport(string reportKind)
        {
            SceneDiagnosticsReport report = new SceneDiagnosticsReport
            {
                schemaVersion = "1.0",
                generatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                unityVersion = Application.unityVersion,
                projectPath = ProjectRoot,
                reportKind = reportKind
            };

            EditorBuildSettingsScene[] buildScenes = EditorBuildSettings.scenes;
            for (int i = 0; i < buildScenes.Length; i++)
            {
                EditorBuildSettingsScene buildScene = buildScenes[i];
                report.buildScenes.Add(new SceneDiagnosticsBuildScene
                {
                    path = buildScene.path,
                    guid = buildScene.guid.ToString(),
                    enabled = buildScene.enabled,
                    buildIndex = i
                });

                report.scenes.Add(ScanBuildScene(buildScene, i));
            }

            return report;
        }

        private static SceneDiagnosticsSceneReport ScanBuildScene(EditorBuildSettingsScene buildScene, int buildIndex)
        {
            SceneDiagnosticsSceneReport sceneReport = new SceneDiagnosticsSceneReport
            {
                scenePath = buildScene.path,
                sceneName = Path.GetFileNameWithoutExtension(buildScene.path),
                buildIndex = buildIndex,
                enabled = buildScene.enabled
            };

            if (string.IsNullOrEmpty(buildScene.path))
            {
                sceneReport.loadError = "Build Settings entry has an empty scene path.";
                AddSceneLoadIssue(sceneReport, sceneReport.loadError);
                return sceneReport;
            }

            string absolutePath = ToAbsoluteProjectPath(buildScene.path);
            if (!File.Exists(absolutePath))
            {
                sceneReport.loadError = "Scene file was not found: " + buildScene.path;
                AddSceneLoadIssue(sceneReport, sceneReport.loadError);
                return sceneReport;
            }

            try
            {
                Scene scene = EditorSceneManager.OpenScene(buildScene.path, OpenSceneMode.Single);
                sceneReport.loaded = scene.IsValid() && scene.isLoaded;
                sceneReport.rootCount = sceneReport.loaded ? scene.rootCount : 0;

                if (!sceneReport.loaded)
                {
                    sceneReport.loadError = "Scene could not be loaded: " + buildScene.path;
                    AddSceneLoadIssue(sceneReport, sceneReport.loadError);
                    return sceneReport;
                }

                SceneDiagnosticsChecks.PopulateSceneReport(sceneReport, scene);
            }
            catch (Exception ex)
            {
                sceneReport.loadError = ex.Message;
                AddSceneLoadIssue(sceneReport, "Scene load failed: " + ex.Message);
            }

            return sceneReport;
        }

        private static void ApplyBaselineDiff(SceneDiagnosticsReport report)
        {
            string baselinePath = Path.Combine(OutputDirectoryAbsolute, BaselineJsonFileName);
            if (!File.Exists(baselinePath))
            {
                return;
            }

            try
            {
                string baselineJson = File.ReadAllText(baselinePath);
                SceneDiagnosticsReport baseline = JsonUtility.FromJson<SceneDiagnosticsReport>(baselineJson);
                report.transformDiff = SceneDiagnosticsTransformDiff.Compare(baseline, report);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Scene Diagnostics could not read baseline: " + ex.Message);
            }
        }

        private static void WriteReport(
            SceneDiagnosticsReport report,
            bool captureBaseline,
            SceneDiagnosticsRunResult result)
        {
            Directory.CreateDirectory(OutputDirectoryAbsolute);

            if (captureBaseline)
            {
                result.jsonPath = Path.Combine(OutputDirectoryAbsolute, BaselineJsonFileName);
                File.WriteAllText(result.jsonPath, JsonUtility.ToJson(report, true));
                return;
            }

            result.jsonPath = Path.Combine(OutputDirectoryAbsolute, LatestJsonFileName);
            result.markdownPath = Path.Combine(OutputDirectoryAbsolute, LatestMarkdownFileName);
            File.WriteAllText(result.jsonPath, JsonUtility.ToJson(report, true));
            File.WriteAllText(result.markdownPath, SceneDiagnosticsMarkdownWriter.Write(report));
        }

        private static void UpdateSummary(SceneDiagnosticsReport report)
        {
            SceneDiagnosticsSummary summary = report.summary;
            summary.sceneCount = report.scenes.Count;
            summary.enabledSceneCount = 0;
            summary.issueCount = 0;
            summary.errorCount = 0;
            summary.warningCount = 0;
            summary.infoCount = 0;
            summary.snapZoneCount = 0;
            summary.importantComponentCount = 0;
            summary.transformSnapshotCount = 0;
            summary.transformChangeCount = report.transformDiff != null ? report.transformDiff.Count : 0;

            foreach (SceneDiagnosticsBuildScene buildScene in report.buildScenes)
            {
                if (buildScene.enabled)
                {
                    summary.enabledSceneCount++;
                }
            }

            foreach (SceneDiagnosticsSceneReport scene in report.scenes)
            {
                summary.issueCount += scene.issues.Count;
                summary.snapZoneCount += scene.snapZones.Count;
                summary.importantComponentCount += scene.importantComponents.Count;
                summary.transformSnapshotCount += scene.transformSnapshots.Count;

                foreach (SceneDiagnosticsIssue issue in scene.issues)
                {
                    if (issue.severity == "error")
                    {
                        summary.errorCount++;
                    }
                    else if (issue.severity == "warning")
                    {
                        summary.warningCount++;
                    }
                    else if (issue.severity == "info")
                    {
                        summary.infoCount++;
                    }
                }
            }
        }

        private static string BuildResultMessage(
            SceneDiagnosticsReport report,
            bool captureBaseline,
            SceneDiagnosticsRunResult result)
        {
            if (captureBaseline)
            {
                return $"Scene Diagnostics baseline captured: {result.jsonPath}";
            }

            return "Scene Diagnostics completed: "
                   + $"{report.summary.sceneCount} scene(s), "
                   + $"{report.summary.issueCount} issue(s), "
                   + $"{report.summary.transformChangeCount} transform change(s). "
                   + $"JSON: {result.jsonPath} Markdown: {result.markdownPath}";
        }

        private static List<string> GetDirtyScenePaths()
        {
            List<string> dirtyScenes = new List<string>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene.isDirty)
                {
                    dirtyScenes.Add(string.IsNullOrEmpty(scene.path) ? scene.name : scene.path);
                }
            }

            return dirtyScenes;
        }

        private static void AddSceneLoadIssue(SceneDiagnosticsSceneReport sceneReport, string message)
        {
            sceneReport.issues.Add(new SceneDiagnosticsIssue
            {
                severity = "error",
                category = "scene_load",
                scenePath = sceneReport.scenePath,
                message = message
            });
        }

        private static string ToAbsoluteProjectPath(string assetPath)
        {
            return Path.Combine(ProjectRoot, assetPath.Replace('/', Path.DirectorySeparatorChar));
        }

        public static string OutputDirectoryAbsolute =>
            Path.Combine(ProjectRoot, OutputDirectoryRelative.Replace('/', Path.DirectorySeparatorChar));

        public static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;
    }
}
