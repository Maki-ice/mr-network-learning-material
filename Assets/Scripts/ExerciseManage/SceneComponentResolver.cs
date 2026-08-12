using UnityEngine;

namespace TryAR.ExerciseManage
{
    /// <summary>
    /// Scene 内の依存コンポーネント解決ポリシーを一か所に寄せるユーティリティ。
    /// Inspector 参照を正規ルートとし、未設定時のみ scene search を行う。
    /// </summary>
    public static class SceneComponentResolver
    {
        public static T ResolveOrFind<T>(T current, string ownerTag, string dependencyName) where T : Object
        {
            if (current != null)
            {
                return current;
            }

            T resolved = Object.FindFirstObjectByType<T>();
            if (resolved == null)
            {
                Debug.LogWarning($"{ownerTag} {dependencyName} was not assigned and could not be found in the scene.");
            }

            return resolved;
        }
    }
}
