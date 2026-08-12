using System.Text;
using UnityEngine;

namespace TryAR.SceneDiagnostics
{
    public static class SceneDiagnosticsPathUtility
    {
        public static string GetHierarchyPath(Transform transform)
        {
            if (transform == null)
            {
                return "";
            }

            StringBuilder builder = new StringBuilder();
            AppendPath(builder, transform);
            return builder.ToString();
        }

        public static string GetHierarchyPath(GameObject gameObject)
        {
            return gameObject != null ? GetHierarchyPath(gameObject.transform) : "";
        }

        public static string GetObjectKey(string scenePath, Transform transform, string primaryComponentType)
        {
            return string.Concat(scenePath, "|", GetHierarchyPath(transform), "|", primaryComponentType ?? "");
        }

        public static SceneDiagnosticsVector3 ToRecord(Vector3 value)
        {
            return new SceneDiagnosticsVector3(value.x, value.y, value.z);
        }

        private static void AppendPath(StringBuilder builder, Transform transform)
        {
            if (transform.parent != null)
            {
                AppendPath(builder, transform.parent);
                builder.Append("/");
            }

            builder.Append(transform.name);
            builder.Append("[");
            builder.Append(transform.GetSiblingIndex());
            builder.Append("]");
        }
    }
}
