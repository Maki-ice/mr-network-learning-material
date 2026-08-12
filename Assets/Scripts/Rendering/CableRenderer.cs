using UnityEngine;

namespace TryAR.Rendering
{
    [RequireComponent(typeof(LineRenderer))]
    public class CableRenderer : MonoBehaviour
    {
        [Header("Connection Points")]
        [Tooltip("ケーブルの始点となるオブジェクト（片方のプラグ）")]
        public Transform startPoint;

        [Tooltip("ケーブルの終点となるオブジェクト（もう片方のプラグ）")]
        public Transform endPoint;

        [Header("Cable Settings")]
        [Tooltip("ケーブルの滑らかさ（点の数）。20～30くらいが推奨")]
        public int segments = 20;

        [Tooltip("ケーブルのたわみ具合。値が大きいほどダルんと垂れ下がる")]
        public float slackHeight = 0.5f;

        private LineRenderer _lineRenderer;

        void Start()
        {
            _lineRenderer = GetComponent<LineRenderer>();
            // 線の点の数を設定
            _lineRenderer.positionCount = segments;
        }

        void Update()
        {
            if (startPoint == null || endPoint == null) return;

            DrawCurve();
        }

        private void DrawCurve()
        {
            Vector3 p0 = startPoint.position;
            Vector3 p2 = endPoint.position;

            // Calculate control point using utility
            Vector3 p1 = BezierCurveUtility.CalculateControlPoint(p0, p2, slackHeight);

            // Generate curve points
            for (int i = 0; i < segments; i++)
            {
                float t = i / (float)(segments - 1);
                Vector3 position = BezierCurveUtility.CalculateQuadraticBezierPoint(t, p0, p1, p2);
                _lineRenderer.SetPosition(i, position);
            }
        }
    }
}
