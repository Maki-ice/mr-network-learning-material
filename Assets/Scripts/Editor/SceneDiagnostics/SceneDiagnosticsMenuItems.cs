using UnityEditor;
using UnityEngine;

namespace TryAR.Editor.SceneDiagnostics
{
    public static class SceneDiagnosticsMenuItems
    {
        [MenuItem("Tools/TryAR/Scene Diagnostics/Open Window")]
        public static void OpenWindow()
        {
            SceneDiagnosticsWindow.Open();
        }

        [MenuItem("Tools/TryAR/Scene Diagnostics/Run All Build Settings Diagnostics")]
        public static void RunAllBuildSettingsDiagnostics()
        {
            SceneDiagnosticsRunResult result = SceneDiagnosticsRunner.RunAllBuildSettingsDiagnostics();
            LogResult(result);
        }

        [MenuItem("Tools/TryAR/Scene Diagnostics/Capture Baseline")]
        public static void CaptureBaseline()
        {
            SceneDiagnosticsRunResult result = SceneDiagnosticsRunner.CaptureBaseline();
            LogResult(result);
        }

        private static void LogResult(SceneDiagnosticsRunResult result)
        {
            if (result.success)
            {
                Debug.Log(result.message);
            }
            else
            {
                Debug.LogWarning(result.message);
            }
        }
    }
}
