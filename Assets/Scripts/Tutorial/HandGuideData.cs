using System;
using UnityEngine;

namespace TryAR.Tutorial
{
    [Serializable]
    public sealed class HandGuideData
    {
        public string guideId;
        public string referencePoint;
        public int fps = 30;
        public string hand = "right";
        public string coordinateType = "local";
        public HandGuideFrame[] frames = Array.Empty<HandGuideFrame>();
    }

    [Serializable]
    public sealed class HandGuideFrame
    {
        public float time;
        public float[] wristPosition = new float[3];
        public float[] wristRotation = new float[4];
        public float[] thumbTipPosition = new float[3];
        public float[] indexTipPosition = new float[3];
    }

    public static class HandGuideVectorUtility
    {
        public static Vector3 ToVector3(float[] values)
        {
            if (values == null || values.Length < 3)
            {
                return Vector3.zero;
            }

            return new Vector3(values[0], values[1], values[2]);
        }

        public static Quaternion ToQuaternion(float[] values)
        {
            if (values == null || values.Length < 4)
            {
                return Quaternion.identity;
            }

            return new Quaternion(values[0], values[1], values[2], values[3]);
        }

        public static float[] FromVector3(Vector3 value)
        {
            return new[] { value.x, value.y, value.z };
        }

        public static float[] FromQuaternion(Quaternion value)
        {
            return new[] { value.x, value.y, value.z, value.w };
        }
    }

    [Serializable]
    public sealed class NamedReferencePoint
    {
        public string name;
        public Transform transform;
    }
}
