using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TryAR.Editor.Development
{
    /// <summary>
    /// 散在するEditorツールを危険度と用途付きで案内する安全な入口。
    /// </summary>
    public sealed class EditorToolCatalogWindow : EditorWindow
    {
        private enum ToolRisk
        {
            ReadOnly,
            ChangesScene,
            Build
        }

        private sealed class ToolEntry
        {
            public ToolEntry(string name, string menuPath, string description, ToolRisk risk)
            {
                Name = name;
                MenuPath = menuPath;
                Description = description;
                Risk = risk;
            }

            public string Name { get; }
            public string MenuPath { get; }
            public string Description { get; }
            public ToolRisk Risk { get; }
        }

        private static readonly IReadOnlyList<ToolEntry> DAILY_TOOLS = new[]
        {
            new ToolEntry(
                "Development State Snapshot",
                "Tools/TryAR/Diagnostics/Copy Development State Snapshot",
                "Scene、Console、Compile、Selection、Prefab Stageを変更せずにクリップボードへコピーします。",
                ToolRisk.ReadOnly),
            new ToolEntry(
                "Scene Diagnostics",
                "Tools/TryAR/Scene Diagnostics/Open Window",
                "Build Settings対象Sceneの診断ウィンドウを開きます。",
                ToolRisk.ReadOnly),
            new ToolEntry(
                "Exercise Scene参照検査",
                "Tools/TryAR/Validate Exercise Scene References",
                "演習SceneのInspector参照切れを検査します。",
                ToolRisk.ReadOnly),
            new ToolEntry(
                "ArUco静止画セルフテスト",
                "Tools/TryAR/Marker Tracking/Run Static Detection Self-Test",
                "既知の静止画でMarker検出経路を確認します。",
                ToolRisk.ReadOnly)
        };

        private static readonly IReadOnlyList<ToolEntry> CHANGE_TOOLS = new[]
        {
            new ToolEntry(
                "高校検証支援UIセットアップ",
                "Tools/TryAR/Setup High School Validation Support UI",
                "現在のSceneへ検証支援UIを配置・更新します。実行前に対象SceneとGit差分を確認してください。",
                ToolRisk.ChangesScene),
            new ToolEntry(
                "現在SceneのButton Input修復",
                "Tools/TryAR/UI/Fix Current Scene Button Input",
                "現在のSceneのEventSystemとButton入力参照を修復します。",
                ToolRisk.ChangesScene),
            new ToolEntry(
                "Plug Scale Batch Updater",
                "Tools/TryAR/Plug Scale Batch Updater",
                "Prefab/Scene内のPlug scaleを一括調整するウィンドウを開きます。",
                ToolRisk.ChangesScene),
            new ToolEntry(
                "Android ArUco Optimized APK",
                "Tools/TryAR/Build/Build Android ArUco Optimized APK",
                "ArUco有効構成でAndroid APKをビルドします。BuildInfoと成果物が更新されます。",
                ToolRisk.Build),
            new ToolEntry(
                "Android ArUco OFF APK",
                "Tools/TryAR/Build/Build Android ArUco OFF APK",
                "ArUco無効構成でAndroid APKをビルドします。BuildInfoと成果物が更新されます。",
                ToolRisk.Build)
        };

        private Vector2 _scroll;

        [MenuItem("Tools/TryAR/00 Tool Catalog", priority = 1)]
        private static void Open()
        {
            var window = GetWindow<EditorToolCatalogWindow>("TryAR Tool Catalog");
            window.minSize = new Vector2(620f, 520f);
            window.Show();
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("TryAR Editor Tool Catalog", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "常用ツールの安全な入口です。Read Onlyは即実行、Scene変更とBuildは内容確認後に実行します。"
                + " 旧メニューから直接実行した場合は、この確認画面を通りません。",
                MessageType.Info);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("プリフライトコマンドをコピー", GUILayout.Height(28f)))
                {
                    EditorGUIUtility.systemCopyBuffer =
                        "powershell.exe -NoProfile -ExecutionPolicy Bypass -File ./tools/dev/preflight.ps1";
                    ShowNotification(new GUIContent("プリフライトコマンドをコピーしました"));
                }

                if (GUILayout.Button("棚卸し文書を表示", GUILayout.Height(28f)))
                {
                    RevealInventory();
                }
            }

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            DrawSection("日常の読取・診断", DAILY_TOOLS);
            EditorGUILayout.Space(10f);
            DrawSection("Scene変更・ビルド", CHANGE_TOOLS);
            EditorGUILayout.Space(10f);
            EditorGUILayout.HelpBox(
                "一回限り・判断保留のツールは Tools/TryAR 以下に残っています。用途・削除候補は"
                + " docs/operations/19_editor_script_inventory.md を確認してください。",
                MessageType.Warning);
            EditorGUILayout.EndScrollView();
        }

        private static void DrawSection(string title, IReadOnlyList<ToolEntry> tools)
        {
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            foreach (ToolEntry tool in tools)
            {
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUILayout.LabelField(tool.Name, EditorStyles.boldLabel);
                        GUILayout.FlexibleSpace();
                        GUILayout.Label(GetRiskLabel(tool.Risk), EditorStyles.miniBoldLabel);
                    }

                    EditorGUILayout.LabelField(tool.Description, EditorStyles.wordWrappedLabel);
                    EditorGUILayout.SelectableLabel(tool.MenuPath, EditorStyles.miniLabel, GUILayout.Height(18f));

                    string buttonText = tool.Risk == ToolRisk.ReadOnly ? "実行" : "内容を確認して実行";
                    if (GUILayout.Button(buttonText, GUILayout.Height(25f)))
                    {
                        Execute(tool);
                    }
                }
            }
        }

        private static string GetRiskLabel(ToolRisk risk)
        {
            return risk switch
            {
                ToolRisk.ReadOnly => "READ ONLY",
                ToolRisk.ChangesScene => "CHANGES SCENE",
                ToolRisk.Build => "BUILD",
                _ => "UNKNOWN"
            };
        }

        private static void Execute(ToolEntry tool)
        {
            if (tool.Risk != ToolRisk.ReadOnly)
            {
                string impact = tool.Risk == ToolRisk.Build
                    ? "ビルドを開始し、生成物やBuildInfoを更新する可能性があります。"
                    : "現在のSceneまたはPrefabを変更する可能性があります。";

                bool accepted = EditorUtility.DisplayDialog(
                    "実行前確認",
                    $"{tool.Name}{Environment.NewLine}{Environment.NewLine}{tool.Description}{Environment.NewLine}{Environment.NewLine}影響: {impact}{Environment.NewLine}"
                    + "対象SceneとGit差分を確認し、必要なら保存してから続行してください。",
                    "実行する",
                    "キャンセル");
                if (!accepted)
                {
                    return;
                }
            }

            if (!EditorApplication.ExecuteMenuItem(tool.MenuPath))
            {
                EditorUtility.DisplayDialog(
                    "ツールを実行できません",
                    $"MenuItemが見つかりませんでした。{Environment.NewLine}{tool.MenuPath}{Environment.NewLine}"
                    + "Unityのコンパイル状態とツール棚卸しを確認してください。",
                    "OK");
            }
        }

        private static void RevealInventory()
        {
            string path = Path.GetFullPath(
                Path.Combine(Application.dataPath, "..", "docs", "operations", "19_editor_script_inventory.md"));
            if (!File.Exists(path))
            {
                EditorUtility.DisplayDialog("文書がありません", path, "OK");
                return;
            }

            EditorUtility.RevealInFinder(path);
        }
    }
}
