using TryAR.SceneDiagnostics;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace TryAR.Editor.SceneDiagnostics
{
    public class SceneDiagnosticsWindow : EditorWindow
    {
        private const string UxmlPath = "Assets/Scripts/Editor/SceneDiagnostics/SceneDiagnosticsWindow.uxml";
        private const string UssPath = "Assets/Scripts/Editor/SceneDiagnostics/SceneDiagnosticsWindow.uss";

        private Label _statusLabel;
        private Label _summaryLabel;
        private Label _jsonPathLabel;
        private Label _markdownPathLabel;
        private TextField _previewText;

        public static void Open()
        {
            SceneDiagnosticsWindow window = GetWindow<SceneDiagnosticsWindow>();
            window.titleContent = new GUIContent("Scene Diagnostics");
            window.minSize = new Vector2(560f, 420f);
        }

        public void CreateGUI()
        {
            rootVisualElement.Clear();

            VisualTreeAsset tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath);
            StyleSheet style = AssetDatabase.LoadAssetAtPath<StyleSheet>(UssPath);

            if (tree != null)
            {
                tree.CloneTree(rootVisualElement);
            }
            else
            {
                BuildFallbackUi(rootVisualElement);
            }

            if (style != null)
            {
                rootVisualElement.styleSheets.Add(style);
            }

            Button runButton = rootVisualElement.Q<Button>("run-button");
            Button baselineButton = rootVisualElement.Q<Button>("baseline-button");
            _statusLabel = rootVisualElement.Q<Label>("status-label");
            _summaryLabel = rootVisualElement.Q<Label>("summary-label");
            _jsonPathLabel = rootVisualElement.Q<Label>("json-path-label");
            _markdownPathLabel = rootVisualElement.Q<Label>("markdown-path-label");
            _previewText = rootVisualElement.Q<TextField>("preview-text");

            if (_previewText != null)
            {
                _previewText.multiline = true;
                _previewText.isReadOnly = true;
            }

            if (runButton != null)
            {
                runButton.clicked += RunDiagnostics;
            }

            if (baselineButton != null)
            {
                baselineButton.clicked += CaptureBaseline;
            }

            SetStatus("Ready.");
        }

        private void RunDiagnostics()
        {
            SetStatus("Running diagnostics...");
            SceneDiagnosticsRunResult result = SceneDiagnosticsRunner.RunAllBuildSettingsDiagnostics();
            UpdateFromResult(result);
        }

        private void CaptureBaseline()
        {
            SetStatus("Capturing baseline...");
            SceneDiagnosticsRunResult result = SceneDiagnosticsRunner.CaptureBaseline();
            UpdateFromResult(result);
        }

        private void UpdateFromResult(SceneDiagnosticsRunResult result)
        {
            SetStatus(result.message);

            if (_jsonPathLabel != null)
            {
                _jsonPathLabel.text = string.IsNullOrEmpty(result.jsonPath) ? "JSON: -" : "JSON: " + result.jsonPath;
            }

            if (_markdownPathLabel != null)
            {
                _markdownPathLabel.text = string.IsNullOrEmpty(result.markdownPath) ? "Markdown: -" : "Markdown: " + result.markdownPath;
            }

            if (_summaryLabel != null)
            {
                _summaryLabel.text = result.report != null
                    ? BuildSummary(result.report)
                    : "No report generated.";
            }

            if (_previewText != null)
            {
                _previewText.value = result.report != null
                    ? SceneDiagnosticsMarkdownWriter.Write(result.report)
                    : result.message;
            }
        }

        private static string BuildSummary(SceneDiagnosticsReport report)
        {
            return $"Scenes {report.summary.sceneCount}, "
                   + $"Issues {report.summary.issueCount} "
                   + $"(E{report.summary.errorCount}/W{report.summary.warningCount}/I{report.summary.infoCount}), "
                   + $"SnapZones {report.summary.snapZoneCount}, "
                   + $"Transform Changes {report.summary.transformChangeCount}";
        }

        private void SetStatus(string message)
        {
            if (_statusLabel != null)
            {
                _statusLabel.text = message;
            }
        }

        private static void BuildFallbackUi(VisualElement root)
        {
            root.Add(new Label("Scene Diagnostics"));
            Button runButton = new Button { name = "run-button", text = "Run Diagnostics" };
            Button baselineButton = new Button { name = "baseline-button", text = "Capture Baseline" };
            root.Add(runButton);
            root.Add(baselineButton);
            root.Add(new Label { name = "status-label", text = "Ready." });
            root.Add(new Label { name = "summary-label" });
            root.Add(new Label { name = "json-path-label" });
            root.Add(new Label { name = "markdown-path-label" });
            root.Add(new TextField { name = "preview-text", multiline = true });
        }
    }
}
