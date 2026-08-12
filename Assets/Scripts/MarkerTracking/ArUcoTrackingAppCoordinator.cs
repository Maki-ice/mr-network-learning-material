using System;
using System.Collections.Generic;
using UnityEngine;

namespace TryAR.MarkerTracking
{
    /// <summary>
    /// 公開版で既存シーン参照を維持するためのオフライン代替。
    /// OpenCV、カメラ画像、ArUco検出処理は公開版に含めない。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ArUcoTrackingAppCoordinator : MonoBehaviour
    {
        private static readonly IReadOnlyDictionary<int, GameObject> EMPTY_MARKER_DICTIONARY =
            new Dictionary<int, GameObject>();

        private static ArUcoTrackingAppCoordinator _instance;

        [Serializable]
        public sealed class MarkerGameObjectPair
        {
            public int markerId;
            public GameObject gameObject;
        }

        [SerializeField]
        private List<MarkerGameObjectPair> m_markerGameObjectPairs = new List<MarkerGameObjectPair>();

        public static ArUcoTrackingAppCoordinator Instance => _instance;
        public IReadOnlyList<MarkerGameObjectPair> MarkerGameObjectPairs => m_markerGameObjectPairs;
        public IReadOnlyDictionary<int, GameObject> MarkerGameObjectDictionary => EMPTY_MARKER_DICTIONARY;
        public bool IsMarkerDetectionEnabled => false;
        public bool IsMarkerTrackingCompleted => false;
        public bool IsManualDetectionControlEnabled => false;

        private void Awake()
        {
            _instance = this;
            enabled = false;
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        public void ToggleCameraDebugMode()
        {
        }

        public void DisableCameraDebugMode()
        {
        }

        public void StartMarkerDetection()
        {
            Debug.Log("[Portfolio] OpenCVマーカー検出は公開版から除外されています。");
        }

        public void StopMarkerDetection()
        {
        }

        public void ResetMarkerDetection()
        {
        }
    }
}
