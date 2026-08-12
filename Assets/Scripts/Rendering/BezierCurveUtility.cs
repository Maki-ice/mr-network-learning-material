using UnityEngine;

namespace TryAR.Rendering
{
    /// <summary>
    /// Utility class for Bezier curve calculations used by cable renderers.
    /// Provides quadratic Bezier curve calculations with natural cable sag.
    /// </summary>
    public static class BezierCurveUtility
    {
        /// <summary>
        /// Calculate a point on a quadratic Bezier curve.
        /// </summary>
        /// <param name="t">Parameter from 0 to 1 along the curve</param>
        /// <param name="p0">Start point</param>
        /// <param name="p1">Control point</param>
        /// <param name="p2">End point</param>
        /// <returns>Position on the curve at parameter t</returns>
        public static Vector3 CalculateQuadraticBezierPoint(float t, Vector3 p0, Vector3 p1, Vector3 p2)
        {
            // B(t) = (1-t)^2 * P0 + 2(1-t)t * P1 + t^2 * P2
            float u = 1 - t;
            float tt = t * t;
            float uu = u * u;

            Vector3 p = (uu * p0) + (2 * u * t * p1) + (tt * p2);
            return p;
        }

        /// <summary>
        /// Generate an array of points along a Bezier curve with natural cable sag.
        /// </summary>
        /// <param name="start">Start point of the cable</param>
        /// <param name="end">End point of the cable</param>
        /// <param name="segments">Number of segments (points will be segments+1)</param>
        /// <param name="slackHeight">Amount of sag (higher = more droopy)</param>
        /// <returns>Array of points along the curve</returns>
        public static Vector3[] GenerateBezierPoints(Vector3 start, Vector3 end, int segments, float slackHeight)
        {
            if (segments < 1)
            {
                Debug.LogWarning("BezierCurveUtility: segments must be at least 1. Clamping to 1.");
                segments = 1;
            }

            Vector3[] points = new Vector3[segments + 1];

            // Calculate control point (midpoint with downward offset)
            Vector3 midPoint = (start + end) / 2f;
            float distance = Vector3.Distance(start, end);
            
            // Scale slack based on distance for natural appearance
            Vector3 controlPoint = midPoint + Vector3.down * (slackHeight * (distance * 0.5f));

            // Generate points along the curve
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                points[i] = CalculateQuadraticBezierPoint(t, start, controlPoint, end);
            }

            return points;
        }

        /// <summary>
        /// Calculate the control point for a natural-looking cable sag.
        /// </summary>
        /// <param name="start">Start point</param>
        /// <param name="end">End point</param>
        /// <param name="slackHeight">Sag multiplier</param>
        /// <returns>Calculated control point</returns>
        public static Vector3 CalculateControlPoint(Vector3 start, Vector3 end, float slackHeight)
        {
            Vector3 midPoint = (start + end) / 2f;
            float distance = Vector3.Distance(start, end);
            return midPoint + Vector3.down * (slackHeight * (distance * 0.5f));
        }
    }
}
