using System.Collections.Generic;
using UnityEngine;

namespace TryAR.SceneDiagnostics
{
    public static class SceneDiagnosticsTransformDiff
    {
        public const float DefaultTolerance = 0.0001f;

        public static List<SceneDiagnosticsTransformChange> Compare(
            SceneDiagnosticsReport baseline,
            SceneDiagnosticsReport current,
            float tolerance = DefaultTolerance)
        {
            List<SceneDiagnosticsTransformChange> changes = new List<SceneDiagnosticsTransformChange>();
            if (baseline == null || current == null)
            {
                return changes;
            }

            Dictionary<string, SceneDiagnosticsTransformSnapshot> before = BuildSnapshotMap(baseline);
            Dictionary<string, SceneDiagnosticsTransformSnapshot> after = BuildSnapshotMap(current);

            foreach (KeyValuePair<string, SceneDiagnosticsTransformSnapshot> pair in before)
            {
                if (!after.TryGetValue(pair.Key, out SceneDiagnosticsTransformSnapshot afterSnapshot))
                {
                    changes.Add(CreateChange("removed", pair.Value, null));
                    continue;
                }

                if (HasChanged(pair.Value, afterSnapshot, tolerance))
                {
                    changes.Add(CreateChange("changed", pair.Value, afterSnapshot));
                }
            }

            foreach (KeyValuePair<string, SceneDiagnosticsTransformSnapshot> pair in after)
            {
                if (!before.ContainsKey(pair.Key))
                {
                    changes.Add(CreateChange("added", null, pair.Value));
                }
            }

            return changes;
        }

        private static Dictionary<string, SceneDiagnosticsTransformSnapshot> BuildSnapshotMap(SceneDiagnosticsReport report)
        {
            Dictionary<string, SceneDiagnosticsTransformSnapshot> map = new Dictionary<string, SceneDiagnosticsTransformSnapshot>();
            foreach (SceneDiagnosticsSceneReport scene in report.scenes)
            {
                foreach (SceneDiagnosticsTransformSnapshot snapshot in scene.transformSnapshots)
                {
                    if (snapshot == null || string.IsNullOrEmpty(snapshot.objectKey))
                    {
                        continue;
                    }

                    map[snapshot.objectKey] = snapshot;
                }
            }

            return map;
        }

        private static bool HasChanged(
            SceneDiagnosticsTransformSnapshot before,
            SceneDiagnosticsTransformSnapshot after,
            float tolerance)
        {
            return !Approximately(before.position, after.position, tolerance)
                   || !Approximately(before.rotation, after.rotation, tolerance)
                   || !Approximately(before.scale, after.scale, tolerance);
        }

        private static bool Approximately(
            SceneDiagnosticsVector3 a,
            SceneDiagnosticsVector3 b,
            float tolerance)
        {
            return Mathf.Abs(a.x - b.x) <= tolerance
                   && Mathf.Abs(a.y - b.y) <= tolerance
                   && Mathf.Abs(a.z - b.z) <= tolerance;
        }

        private static SceneDiagnosticsTransformChange CreateChange(
            string changeType,
            SceneDiagnosticsTransformSnapshot before,
            SceneDiagnosticsTransformSnapshot after)
        {
            SceneDiagnosticsTransformSnapshot source = after ?? before;
            SceneDiagnosticsTransformChange change = new SceneDiagnosticsTransformChange
            {
                changeType = changeType,
                scenePath = source != null ? source.scenePath : "",
                objectKey = source != null ? source.objectKey : "",
                hierarchyPath = source != null ? source.hierarchyPath : "",
                primaryComponentType = source != null ? source.primaryComponentType : ""
            };

            if (before != null)
            {
                change.beforePosition = before.position;
                change.beforeRotation = before.rotation;
                change.beforeScale = before.scale;
            }

            if (after != null)
            {
                change.afterPosition = after.position;
                change.afterRotation = after.rotation;
                change.afterScale = after.scale;
            }

            return change;
        }
    }
}
