using UnityEngine;

namespace TryAR.ExerciseManage
{
    /// <summary>
    /// 学習モード（NWStudyScene）での選択対象となるオブジェクトが実装するインターフェース。
    /// デバイスとケーブルを統一的に扱うために使用する。
    /// </summary>
    public interface IStudyTarget
    {
        /// <summary>
        /// 表示名
        /// </summary>
        string TargetDisplayName { get; }

        /// <summary>
        /// デバイス情報のカテゴリ
        /// </summary>
        DeviceType TargetCategory { get; }

        /// <summary>
        /// オブジェクトの実体
        /// </summary>
        GameObject GameObject { get; }

        /// <summary>
        /// コンポーネント自体を取得
        /// </summary>
        T GetComponent<T>();
    }
}
