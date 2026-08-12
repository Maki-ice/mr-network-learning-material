namespace TryAR.SceneDiagnostics
{
    /// <summary>
    /// Scene Diagnostics実行前のScene setupを復元できるか判定する純粋ロジック。
    /// </summary>
    public static class SceneDiagnosticsSceneSetupPolicy
    {
        /// <summary>
        /// ロード済みSceneが存在し、activeなロード済みSceneが正確に1つなら復元可能とする。
        /// </summary>
        public static bool CanRestore(bool hasLoadedScene, int activeLoadedSceneCount)
        {
            return hasLoadedScene && activeLoadedSceneCount == 1;
        }
    }
}
