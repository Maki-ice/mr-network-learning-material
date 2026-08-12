using TMPro;
using UnityEngine;

namespace TryAR.UI
{
    [RequireComponent(typeof(TMP_Text))]
    public class BuildTimestampDisplay : MonoBehaviour
    {
        private const string DefaultResourcePath = "BuildInfo";

        [SerializeField] private TMP_Text _targetText;
        [SerializeField] private string _resourcePath = DefaultResourcePath;

        private void Awake()
        {
            if (_targetText == null)
            {
                _targetText = GetComponent<TMP_Text>();
            }
        }

        private void Start()
        {
            Refresh();
        }

        public void Refresh()
        {
            if (_targetText == null)
            {
                return;
            }

            _targetText.text = BuildTimestampProvider.GetDisplayText(_resourcePath);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (_targetText == null)
            {
                _targetText = GetComponent<TMP_Text>();
            }
        }
#endif
    }

    public static class BuildTimestampProvider
    {
        public static string GetDisplayText(string resourcePath)
        {
            if (string.IsNullOrWhiteSpace(resourcePath))
            {
                resourcePath = "BuildInfo";
            }

            var buildInfoAsset = Resources.Load<TextAsset>(resourcePath);
            if (buildInfoAsset == null)
            {
                return "Build: not generated";
            }

            try
            {
                var buildInfo = JsonUtility.FromJson<BuildTimestampData>(buildInfoAsset.text);
                if (!string.IsNullOrWhiteSpace(buildInfo.buildTimeLocal))
                {
                    if (!string.IsNullOrWhiteSpace(buildInfo.gitCommit)
                        && !string.Equals(buildInfo.gitCommit, "unknown", System.StringComparison.OrdinalIgnoreCase))
                    {
                        string shortCommit = buildInfo.gitCommit.Substring(
                            0,
                            System.Math.Min(8, buildInfo.gitCommit.Length));
                        string dirtySuffix = buildInfo.gitDirty ? " dirty" : string.Empty;
                        return $"Build: {buildInfo.buildTimeLocal} ({shortCommit}{dirtySuffix})";
                    }

                    return $"Build: {buildInfo.buildTimeLocal}";
                }
            }
            catch
            {
                return "Build: invalid info";
            }

            return "Build: unknown";
        }

        [System.Serializable]
        private sealed class BuildTimestampData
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
