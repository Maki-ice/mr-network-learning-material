using System.Text;
using TryAR.SceneDiagnostics;

namespace TryAR.Editor.SceneDiagnostics
{
    public static class SceneDiagnosticsMarkdownWriter
    {
        public static string Write(SceneDiagnosticsReport report)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("# Scene Diagnostics");
            sb.AppendLine();
            sb.AppendLine($"Generated: {report.generatedAt}");
            sb.AppendLine($"Unity: {report.unityVersion}");
            sb.AppendLine($"Report Kind: {report.reportKind}");
            sb.AppendLine();

            sb.AppendLine("## Summary");
            sb.AppendLine();
            sb.AppendLine($"- Scenes: {report.summary.sceneCount} ({report.summary.enabledSceneCount} enabled)");
            sb.AppendLine($"- Issues: {report.summary.issueCount} (errors: {report.summary.errorCount}, warnings: {report.summary.warningCount}, info: {report.summary.infoCount})");
            sb.AppendLine($"- SnapZones: {report.summary.snapZoneCount}");
            sb.AppendLine($"- Important Components: {report.summary.importantComponentCount}");
            sb.AppendLine($"- Transform Snapshots: {report.summary.transformSnapshotCount}");
            sb.AppendLine($"- Transform Changes: {report.summary.transformChangeCount}");
            sb.AppendLine();

            sb.AppendLine("## Build Settings Scenes");
            sb.AppendLine();
            foreach (SceneDiagnosticsBuildScene buildScene in report.buildScenes)
            {
                string enabled = buildScene.enabled ? "enabled" : "disabled";
                sb.AppendLine($"- [{buildScene.buildIndex}] {buildScene.path} ({enabled})");
            }
            sb.AppendLine();

            sb.AppendLine("## Scene Results");
            sb.AppendLine();
            foreach (SceneDiagnosticsSceneReport scene in report.scenes)
            {
                WriteScene(sb, scene);
            }

            if (report.transformDiff != null && report.transformDiff.Count > 0)
            {
                sb.AppendLine("## Transform Diff");
                sb.AppendLine();
                foreach (SceneDiagnosticsTransformChange change in report.transformDiff)
                {
                    sb.AppendLine($"- {change.changeType}: `{change.scenePath}` / `{change.hierarchyPath}` / `{change.primaryComponentType}`");
                }
                sb.AppendLine();
            }

            return sb.ToString();
        }

        private static void WriteScene(StringBuilder sb, SceneDiagnosticsSceneReport scene)
        {
            string enabled = scene.enabled ? "enabled" : "disabled";
            sb.AppendLine($"### {scene.sceneName}");
            sb.AppendLine();
            sb.AppendLine($"- Path: `{scene.scenePath}`");
            sb.AppendLine($"- Build Settings: index {scene.buildIndex}, {enabled}");
            sb.AppendLine($"- Loaded: {scene.loaded}");
            sb.AppendLine($"- Root Objects: {scene.rootCount}");
            sb.AppendLine($"- Issues: {scene.issues.Count}");
            sb.AppendLine($"- SnapZones: {scene.snapZones.Count}");
            sb.AppendLine($"- Important Components: {scene.importantComponents.Count}");
            sb.AppendLine($"- Transform Snapshots: {scene.transformSnapshots.Count}");
            sb.AppendLine();

            if (!string.IsNullOrEmpty(scene.loadError))
            {
                sb.AppendLine($"Load Error: {scene.loadError}");
                sb.AppendLine();
            }

            if (scene.issues.Count == 0)
            {
                sb.AppendLine("No issues found.");
                sb.AppendLine();
                return;
            }

            sb.AppendLine("| Severity | Category | Object | Component | Property | Message |");
            sb.AppendLine("| --- | --- | --- | --- | --- | --- |");
            foreach (SceneDiagnosticsIssue issue in scene.issues)
            {
                sb.AppendLine(
                    $"| {Escape(issue.severity)} | {Escape(issue.category)} | `{Escape(issue.gameObjectPath)}` | `{Escape(issue.componentType)}` | `{Escape(issue.propertyPath)}` | {Escape(issue.message)} |");
            }
            sb.AppendLine();
        }

        private static string Escape(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "";
            }

            return value.Replace("|", "\\|").Replace("\r", " ").Replace("\n", " ");
        }
    }
}
