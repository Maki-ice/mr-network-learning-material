using UnityEngine;

namespace TryAR.ExerciseManage
{
    /// <summary>
    /// Scenario asset used by the start menu and exercise scene loader.
    /// Legacy AnswerKey is still supported, but new scenarios should prefer
    /// the structured Devices/Connections definition.
    /// </summary>
    [CreateAssetMenu(fileName = "NewScenario", menuName = "TryAR/Scenario Data", order = 1)]
    public class ScenarioData : ScriptableObject
    {
        [Header("Basic Info")]
        [Tooltip("Stable scenario identifier.")]
        public int ScenarioId;

        [Tooltip("Scenario display name.")]
        public string ScenarioName;

        [TextArea(3, 5)]
        [Tooltip("Scenario description shown in the UI.")]
        public string Description;

        [Header("Thumbnail")]
        [Tooltip("Optional thumbnail image shown in the scenario selection UI.")]
        public Sprite Thumbnail;

        [Header("Exercise Settings")]
        [Tooltip("Number of devices used in this scenario.")]
        public int DeviceCount;

        [Tooltip("Difficulty level from 1 to 5.")]
        [Range(1, 5)]
        public int Difficulty = 1;

        [Header("Structured Definition")]
        [Tooltip("Canonical device definitions for the scenario.")]
        public ScenarioDeviceData[] Devices;

        [Tooltip("Canonical connection definitions for the scenario.")]
        public ScenarioConnectionDefinition[] Connections;

        [Tooltip("Optional constraints for future generation and validation.")]
        public ScenarioConstraintData[] Constraints;

        [Header("Legacy Answer Key")]
        [Tooltip("Legacy answer key. Kept for backwards compatibility.")]
        public TargetConnectionData[] AnswerKey;

        public bool HasStructuredDefinition =>
            Devices != null && Devices.Length > 0 &&
            Connections != null && Connections.Length > 0;

        /// <summary>
        /// Human-readable label for the configured difficulty.
        /// </summary>
        public string DifficultyText
        {
            get
            {
                return Difficulty switch
                {
                    1 => "Beginner",
                    2 => "Easy",
                    3 => "Intermediate",
                    4 => "Advanced",
                    5 => "Expert",
                    _ => "Unknown"
                };
            }
        }
    }

    /// <summary>
    /// Legacy answer-key connection data stored in older scenario assets.
    /// </summary>
    [System.Serializable]
    public class TargetConnectionData
    {
        [Tooltip("Legacy device name or alias for the first endpoint.")]
        public string DeviceA;

        [Tooltip("Legacy port name or alias for the first endpoint.")]
        public string PortA;

        [Tooltip("Legacy device name or alias for the second endpoint.")]
        public string DeviceB;

        [Tooltip("Legacy port name or alias for the second endpoint.")]
        public string PortB;

        [Tooltip("Cable type used for the connection.")]
        public CableType CableType;
    }

    /// <summary>
    /// Canonical device definition that supports multiple instances
    /// of the same DeviceType in a single scenario.
    /// </summary>
    [System.Serializable]
    public class ScenarioDeviceData
    {
        [Tooltip("Unique device ID inside the scenario. Example: router_1")]
        public string DeviceId;

        [Tooltip("Optional display name. If empty, DeviceId is used.")]
        public string DisplayName;

        [Tooltip("Logical device type for validation and UI rendering.")]
        public DeviceType DeviceType;
    }

    /// <summary>
    /// Canonical connection definition based on device instance IDs.
    /// </summary>
    [System.Serializable]
    public class ScenarioConnectionDefinition
    {
        [Tooltip("Source device ID.")]
        public string DeviceAId;

        [Tooltip("Source port ID. Example: lan1")]
        public string PortAId;

        [Tooltip("Destination device ID.")]
        public string DeviceBId;

        [Tooltip("Destination port ID. Example: wan")]
        public string PortBId;

        [Tooltip("Cable type used for the connection.")]
        public CableType CableType;
    }

    /// <summary>
    /// Optional scenario constraints for future generation, validation,
    /// and adaptive difficulty control.
    /// </summary>
    [System.Serializable]
    public class ScenarioConstraintData
    {
        [Tooltip("Stable constraint identifier.")]
        public string ConstraintId;

        [Tooltip("Constraint category. Example: topology, learning_goal")]
        public string ConstraintType;

        [TextArea(2, 4)]
        [Tooltip("Constraint description for humans or AI systems.")]
        public string Description;
    }
}
