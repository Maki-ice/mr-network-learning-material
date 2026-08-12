using System.Collections.Generic;
using UnityEngine;

namespace TryAR.MarkerTracking
{
    /// <summary>
    /// 公開版で既存シーン参照を維持するための無効化済みコンポーネント。
    /// OpenCV for Unity とマーカー検出処理は公開版に含めない。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ArUcoMarkerTracking : MonoBehaviour
    {
        private static readonly IReadOnlyCollection<int> EMPTY_MARKER_IDS = new int[0];

        public int DivideNumber => 1;
        public bool IsReady => false;
        public bool IsDetectionRunning => false;
        public IReadOnlyCollection<int> DetectedMarkerIds => EMPTY_MARKER_IDS;

        public bool IsMarkerDetected(int markerId) => false;

        public void ClearDetectedMarkers()
        {
        }

        private void Awake()
        {
            enabled = false;
        }
    }
}
