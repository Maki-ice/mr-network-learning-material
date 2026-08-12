using System;
using System.Collections.Generic;

namespace TryAR.SceneDiagnostics
{
    [Serializable]
    public class SceneDiagnosticsReport
    {
        public string schemaVersion = "1.0";
        public string generatedAt = "";
        public string unityVersion = "";
        public string projectPath = "";
        public string reportKind = "latest";
        public SceneDiagnosticsSummary summary = new SceneDiagnosticsSummary();
        public List<SceneDiagnosticsBuildScene> buildScenes = new List<SceneDiagnosticsBuildScene>();
        public List<SceneDiagnosticsSceneReport> scenes = new List<SceneDiagnosticsSceneReport>();
        public List<SceneDiagnosticsTransformChange> transformDiff = new List<SceneDiagnosticsTransformChange>();
    }

    [Serializable]
    public class SceneDiagnosticsSummary
    {
        public int sceneCount;
        public int enabledSceneCount;
        public int issueCount;
        public int errorCount;
        public int warningCount;
        public int infoCount;
        public int snapZoneCount;
        public int importantComponentCount;
        public int transformSnapshotCount;
        public int transformChangeCount;
    }

    [Serializable]
    public class SceneDiagnosticsBuildScene
    {
        public string path = "";
        public string guid = "";
        public bool enabled;
        public int buildIndex;
    }

    [Serializable]
    public class SceneDiagnosticsSceneReport
    {
        public string sceneName = "";
        public string scenePath = "";
        public int buildIndex;
        public bool enabled;
        public bool loaded;
        public string loadError = "";
        public int rootCount;
        public List<SceneDiagnosticsIssue> issues = new List<SceneDiagnosticsIssue>();
        public List<SceneDiagnosticsComponentRecord> importantComponents = new List<SceneDiagnosticsComponentRecord>();
        public List<SceneDiagnosticsSnapZoneRecord> snapZones = new List<SceneDiagnosticsSnapZoneRecord>();
        public List<SceneDiagnosticsDeviceRecord> networkDevices = new List<SceneDiagnosticsDeviceRecord>();
        public List<SceneDiagnosticsPortRecord> networkPorts = new List<SceneDiagnosticsPortRecord>();
        public List<SceneDiagnosticsCableRecord> networkCables = new List<SceneDiagnosticsCableRecord>();
        public List<SceneDiagnosticsTransformSnapshot> transformSnapshots = new List<SceneDiagnosticsTransformSnapshot>();
    }

    [Serializable]
    public class SceneDiagnosticsIssue
    {
        public string severity = "";
        public string category = "";
        public string scenePath = "";
        public string gameObjectPath = "";
        public string componentType = "";
        public string propertyPath = "";
        public string message = "";
    }

    [Serializable]
    public class SceneDiagnosticsComponentRecord
    {
        public string componentType = "";
        public string gameObjectPath = "";
        public bool activeSelf;
        public bool activeInHierarchy;
        public SceneDiagnosticsTransformRecord transform = new SceneDiagnosticsTransformRecord();
        public List<SceneDiagnosticsFieldRecord> fields = new List<SceneDiagnosticsFieldRecord>();
    }

    [Serializable]
    public class SceneDiagnosticsFieldRecord
    {
        public string name = "";
        public string value = "";
    }

    [Serializable]
    public class SceneDiagnosticsSnapZoneRecord
    {
        public string gameObjectPath = "";
        public bool activeSelf;
        public bool activeInHierarchy;
        public bool hasBoxCollider;
        public bool boxColliderIsTrigger;
        public bool hasAudioSource;
        public string fallbackSnapTargetPath = "";
        public SceneDiagnosticsTransformRecord transform = new SceneDiagnosticsTransformRecord();
        public List<SceneDiagnosticsSnapConfigRecord> allowedObjects = new List<SceneDiagnosticsSnapConfigRecord>();
    }

    [Serializable]
    public class SceneDiagnosticsSnapConfigRecord
    {
        public string allowedType = "";
        public string visualGhostPath = "";
        public string snapTargetPath = "";
        public SceneDiagnosticsVector3 positionOffset = new SceneDiagnosticsVector3();
        public SceneDiagnosticsVector3 rotationOffset = new SceneDiagnosticsVector3();
    }

    [Serializable]
    public class SceneDiagnosticsDeviceRecord
    {
        public string gameObjectPath = "";
        public string deviceName = "";
        public string deviceType = "";
        public int portCount;
        public List<string> portPaths = new List<string>();
    }

    [Serializable]
    public class SceneDiagnosticsPortRecord
    {
        public string gameObjectPath = "";
        public string portType = "";
        public string parentDevicePath = "";
        public string parentDeviceName = "";
        public string linkedSnapZonePath = "";
    }

    [Serializable]
    public class SceneDiagnosticsCableRecord
    {
        public string gameObjectPath = "";
        public string cableId = "";
        public string cableType = "";
        public string plugAPath = "";
        public string plugBPath = "";
        public List<string> connectorPaths = new List<string>();
    }

    [Serializable]
    public class SceneDiagnosticsTransformSnapshot
    {
        public string scenePath = "";
        public string objectKey = "";
        public string hierarchyPath = "";
        public string gameObjectName = "";
        public string primaryComponentType = "";
        public bool activeSelf;
        public bool activeInHierarchy;
        public SceneDiagnosticsVector3 position = new SceneDiagnosticsVector3();
        public SceneDiagnosticsVector3 rotation = new SceneDiagnosticsVector3();
        public SceneDiagnosticsVector3 scale = new SceneDiagnosticsVector3();
    }

    [Serializable]
    public class SceneDiagnosticsTransformChange
    {
        public string changeType = "";
        public string scenePath = "";
        public string objectKey = "";
        public string hierarchyPath = "";
        public string primaryComponentType = "";
        public SceneDiagnosticsVector3 beforePosition = new SceneDiagnosticsVector3();
        public SceneDiagnosticsVector3 afterPosition = new SceneDiagnosticsVector3();
        public SceneDiagnosticsVector3 beforeRotation = new SceneDiagnosticsVector3();
        public SceneDiagnosticsVector3 afterRotation = new SceneDiagnosticsVector3();
        public SceneDiagnosticsVector3 beforeScale = new SceneDiagnosticsVector3();
        public SceneDiagnosticsVector3 afterScale = new SceneDiagnosticsVector3();
    }

    [Serializable]
    public class SceneDiagnosticsTransformRecord
    {
        public SceneDiagnosticsVector3 position = new SceneDiagnosticsVector3();
        public SceneDiagnosticsVector3 rotation = new SceneDiagnosticsVector3();
        public SceneDiagnosticsVector3 scale = new SceneDiagnosticsVector3();
    }

    [Serializable]
    public class SceneDiagnosticsVector3
    {
        public float x;
        public float y;
        public float z;

        public SceneDiagnosticsVector3()
        {
        }

        public SceneDiagnosticsVector3(float x, float y, float z)
        {
            this.x = x;
            this.y = y;
            this.z = z;
        }
    }
}
