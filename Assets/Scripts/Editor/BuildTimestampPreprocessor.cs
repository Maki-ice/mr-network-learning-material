using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace TryAR.Editor.Development
{
    /// <summary>
    /// ビルド時にGit追跡対象外のResources領域へBuildInfoを生成する。
    /// </summary>
    public sealed class BuildTimestampPreprocessor : IPreprocessBuildWithReport
    {
        private const string RESOURCE_DIRECTORY = "Assets/Generated/BuildMetadata/Resources";
        private const string BUILD_INFO_PATH = RESOURCE_DIRECTORY + "/BuildInfo.json";
        private const int GIT_TIMEOUT_MILLISECONDS = 3000;

        public int callbackOrder => -1000;

        /// <summary>
        /// Playerビルド前にBuildInfoを更新する。
        /// </summary>
        public void OnPreprocessBuild(BuildReport report)
        {
            WriteBuildInfo(report.summary.platform.ToString());
        }

        /// <summary>
        /// 現在のEditor設定を使ってBuildInfoを手動生成する。
        /// </summary>
        [MenuItem("Tools/TryAR/Build Info/Generate BuildInfo Now")]
        public static void GenerateBuildInfoNow()
        {
            WriteBuildInfo(EditorUserBuildSettings.activeBuildTarget.ToString());
        }

        private static void WriteBuildInfo(string platform)
        {
            Directory.CreateDirectory(RESOURCE_DIRECTORY);

            DateTimeOffset utcNow = DateTimeOffset.UtcNow;
            DateTimeOffset localTime = ConvertToTokyoTime(utcNow);
            GitBuildState git = GetGitBuildState();
            string json = JsonUtility.ToJson(
                new BuildInfoData
                {
                    buildTimeUtc = utcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'"),
                    buildTimeLocal = localTime.ToString("yyyy-MM-dd HH:mm:ss 'JST'"),
                    unityVersion = Application.unityVersion,
                    platform = platform,
                    gitCommit = git.commit,
                    gitBranch = git.branch,
                    gitDirty = git.dirty
                },
                true);

            File.WriteAllText(BUILD_INFO_PATH, json);
            AssetDatabase.ImportAsset(BUILD_INFO_PATH, ImportAssetOptions.ForceUpdate);

            string shortCommit = string.IsNullOrEmpty(git.commit)
                ? "unknown"
                : git.commit.Substring(0, Math.Min(8, git.commit.Length));
            Debug.Log($"[BuildTimestampPreprocessor] Updated {BUILD_INFO_PATH}: "
                      + $"{localTime:yyyy-MM-dd HH:mm:ss} JST, commit={shortCommit}, dirty={git.dirty}");
        }

        private static GitBuildState GetGitBuildState()
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string commit = RunGit(projectRoot, "rev-parse HEAD");
            string branch = RunGit(projectRoot, "branch --show-current");
            string status = RunGit(projectRoot, "status --porcelain");
            return new GitBuildState
            {
                commit = string.IsNullOrWhiteSpace(commit) ? "unknown" : commit.Trim(),
                branch = string.IsNullOrWhiteSpace(branch) ? "detached" : branch.Trim(),
                dirty = !string.IsNullOrWhiteSpace(status)
            };
        }

        private static string RunGit(string projectRoot, string arguments)
        {
            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = "git",
                    Arguments = $"-C \"{projectRoot}\" {arguments}",
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };

                using Process process = Process.Start(startInfo);
                if (process == null)
                {
                    return string.Empty;
                }

                Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
                Task<string> errorTask = process.StandardError.ReadToEndAsync();
                if (!process.WaitForExit(GIT_TIMEOUT_MILLISECONDS))
                {
                    TryKill(process);
                    return string.Empty;
                }

                if (!Task.WaitAll(new Task[] { outputTask, errorTask }, 1000)
                    || process.ExitCode != 0)
                {
                    return string.Empty;
                }

                return outputTask.Result;
            }
            catch
            {
                return string.Empty;
            }
        }

        private static void TryKill(Process process)
        {
            try
            {
                if (!process.HasExited)
                {
                    process.Kill();
                    process.WaitForExit(1000);
                }
            }
            catch
            {
                // Git provenance is optional; the build itself should continue.
            }
        }

        private static DateTimeOffset ConvertToTokyoTime(DateTimeOffset utcTime)
        {
            try
            {
                var tokyo = TimeZoneInfo.FindSystemTimeZoneById("Tokyo Standard Time");
                return TimeZoneInfo.ConvertTime(utcTime, tokyo);
            }
            catch (TimeZoneNotFoundException)
            {
                return utcTime.ToOffset(TimeSpan.FromHours(9));
            }
            catch (InvalidTimeZoneException)
            {
                return utcTime.ToOffset(TimeSpan.FromHours(9));
            }
        }

        private sealed class GitBuildState
        {
            public string commit = "unknown";
            public string branch = "detached";
            public bool dirty;
        }

        [Serializable]
        private sealed class BuildInfoData
        {
            public string buildTimeUtc;
            public string buildTimeLocal;
            public string unityVersion;
            public string platform;
            public string gitCommit;
            public string gitBranch;
            public bool gitDirty;
        }
    }
}
