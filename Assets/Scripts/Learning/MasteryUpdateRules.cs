namespace TryAR.Learning
{
    /// <summary>
    /// 理解度更新ルール v0 の係数（ADAPTIVE_GENERATION_ARCHITECTURE.md §5 の表が正）。
    /// D1（6/19 検証ログ分析）の結果で調整する唯一の場所。ロジック側に係数を埋め込まないこと。
    /// </summary>
    public static class MasteryUpdateRules
    {
        /// <summary>未観測概念の初期理解度（中立）</summary>
        public const float INITIAL_MASTERY = 0.5f;

        /// <summary>CHECK で誤接続（同セッション初回）</summary>
        public const float WRONG_ATTEMPT_DELTA = -0.05f;

        /// <summary>同一セッション内で同じ誤り（errorType+conceptId）の2回目以降</summary>
        public const float REPEATED_ERROR_DELTA = -0.10f;

        /// <summary>完了かつヒント少・短時間（速い正解）</summary>
        public const float FAST_CORRECT_DELTA = 0.10f;

        /// <summary>完了したがヒント多め・時間長め</summary>
        public const float HINTED_CORRECT_DELTA = 0.03f;

        /// <summary>未完了（interrupted / failed）</summary>
        public const float INCOMPLETE_DELTA = -0.15f;

        /// <summary>「短時間で正解」とみなす所要秒数の上限</summary>
        public const float FAST_COMPLETION_SECONDS = 600f;

        /// <summary>「ヒント少なめ」とみなすヒント要求回数の上限</summary>
        public const int FAST_COMPLETION_MAX_HINTS = 1;
    }
}
