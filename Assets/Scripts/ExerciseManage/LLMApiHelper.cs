using System.IO;
using UnityEngine;

namespace TryAR.ExerciseManage
{
    /// <summary>
    /// 公開版で使用するローカル教材文と表示用ユーティリティ。
    /// 認証情報の読込、HTTP通信、APIレスポンス解析は含まない。
    /// </summary>
    public static class LLMApiHelper
    {
        public static string LoadTextFile(string folderName, string fileName, string tag)
        {
            if (string.IsNullOrWhiteSpace(folderName) || string.IsNullOrWhiteSpace(fileName))
            {
                return string.Empty;
            }

            string path = Path.Combine(Application.streamingAssetsPath, folderName, fileName);
            if (!File.Exists(path))
            {
                return string.Empty;
            }

            try
            {
                return File.ReadAllText(path);
            }
            catch (IOException exception)
            {
                Debug.LogWarning($"{tag} 教材文を読み込めませんでした: {exception.Message}");
                return string.Empty;
            }
        }

        public static string FormatTime(float seconds)
        {
            if (seconds < 60f)
            {
                return $"{seconds:F1}秒";
            }

            int minutes = (int)(seconds / 60f);
            int remainingSeconds = (int)(seconds % 60f);
            return $"{minutes}分{remainingSeconds}秒";
        }
    }
}
