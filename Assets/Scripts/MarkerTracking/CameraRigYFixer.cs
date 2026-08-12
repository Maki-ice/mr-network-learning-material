using UnityEngine;

namespace TryAR.MarkerTracking
{
    /// <summary>
    /// Fixes the Y position of the OVRCameraRig to prevent vertical drift.
    /// Attach this script to the CameraRig GameObject.
    /// OVRCameraRigのY位置を固定し、垂直方向のドリフトを防止します。
    /// このスクリプトをCameraRig GameObjectにアタッチしてください。
    /// </summary>
    public class CameraRigYFixer : MonoBehaviour
    {
        [SerializeField, Tooltip("The Y position to fix the CameraRig to")]
        private float m_fixedYPosition = 0f;

        [SerializeField, Tooltip("Enable/disable the Y position fix")]
        private bool m_enableFix = true;

        [SerializeField, Tooltip("Log Y position changes to console for debugging")]
        private bool m_debugLog = false;

        [SerializeField, Min(0.1f), Tooltip("Minimum interval between debug logs.")]
        private float m_debugLogIntervalSeconds = 1f;

        private float m_nextDebugLogTime;

        /// <summary>
        /// LateUpdate is called after all Update functions have been called.
        /// This ensures the Y position is fixed after OVRManager updates the CameraRig.
        /// </summary>
        private void LateUpdate()
        {
            if (!m_enableFix) return;

            Vector3 currentPosition = transform.position;
            float yDifference = currentPosition.y - m_fixedYPosition;
            
            if (Mathf.Abs(yDifference) > 0.0001f)
            {
                if (m_debugLog && Time.unscaledTime >= m_nextDebugLogTime)
                {
                    m_nextDebugLogTime = Time.unscaledTime + m_debugLogIntervalSeconds;
                    Debug.Log($"[CameraRigYFixer] Y position drift detected: {currentPosition.y:F6} → {m_fixedYPosition:F6} (diff: {yDifference:F6})");
                }
                
                transform.position = new Vector3(
                    currentPosition.x,
                    m_fixedYPosition,
                    currentPosition.z
                );
            }
        }

        /// <summary>
        /// Enables the Y position fix.
        /// </summary>
        public void EnableFix()
        {
            m_enableFix = true;
        }

        /// <summary>
        /// Disables the Y position fix.
        /// </summary>
        public void DisableFix()
        {
            m_enableFix = false;
        }

        /// <summary>
        /// Sets the fixed Y position value.
        /// </summary>
        /// <param name="yPosition">The Y position to fix to</param>
        public void SetFixedYPosition(float yPosition)
        {
            m_fixedYPosition = yPosition;
        }

        /// <summary>
        /// 現在固定しているY値。Recenter 補正などで基準を読み取るために公開する。
        /// </summary>
        public float FixedYPosition => m_fixedYPosition;

        /// <summary>
        /// Y固定が有効かどうか。
        /// </summary>
        public bool IsFixEnabled => m_enableFix;
    }
}
