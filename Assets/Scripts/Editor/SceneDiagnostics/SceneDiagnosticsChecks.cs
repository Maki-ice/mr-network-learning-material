using System;
using System.Collections.Generic;
using TryAR.ExerciseManage;
using TryAR.PlantUML;
using TryAR.SceneDiagnostics;
using TryAR.Snap;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TryAR.Editor.SceneDiagnostics
{
    public static class SceneDiagnosticsChecks
    {
        private static readonly Type[] ImportantComponentTypes =
        {
            typeof(SimpleSnapZone),
            typeof(SnapZoneManager),
            typeof(SnapObjectType),
            typeof(NetworkDeviceIdentity),
            typeof(NetworkPortIdentity),
            typeof(NetworkCableIdentity),
            typeof(CableConnectorIdentity),
            typeof(NetworkExerciseManager),
            typeof(NetworkConnectionScanner),
            typeof(NetworkDiagramExporter),
            typeof(ExercisePanelController),
            typeof(ExerciseFeedbackFlowController),
            typeof(AIFeedbackManager),
            typeof(AIHintManager),
            typeof(FeedbackPanelController),
            typeof(DeviceLearningManager)
        };

        public static void PopulateSceneReport(SceneDiagnosticsSceneReport report, Scene scene)
        {
            List<GameObject> objects = GetAllSceneObjects(scene);

            CheckMissingScripts(report, objects);
            CheckMissingObjectReferences(report, objects);
            AddImportantComponentRecords(report, objects);
            CheckSnapZones(report, objects);
            CheckNetworkIdentities(report, objects);
            CheckManagers(report, objects);
            CheckDiagramComponents(report, objects);
            AddTransformSnapshots(report, objects);
        }

        private static void CheckMissingScripts(SceneDiagnosticsSceneReport report, List<GameObject> objects)
        {
            foreach (GameObject gameObject in objects)
            {
                int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(gameObject);
                if (count > 0)
                {
                    AddIssue(
                        report,
                        "error",
                        "missing_script",
                        gameObject,
                        "",
                        "",
                        $"GameObject has {count} missing script component(s).");
                }
            }
        }

        private static void CheckMissingObjectReferences(SceneDiagnosticsSceneReport report, List<GameObject> objects)
        {
            foreach (GameObject gameObject in objects)
            {
                Component[] components = gameObject.GetComponents<Component>();
                foreach (Component component in components)
                {
                    if (component == null)
                    {
                        continue;
                    }

                    SerializedObject serializedObject;
                    try
                    {
                        serializedObject = new SerializedObject(component);
                    }
                    catch
                    {
                        continue;
                    }

                    SerializedProperty property = serializedObject.GetIterator();
                    bool enterChildren = true;
                    while (property.NextVisible(enterChildren))
                    {
                        enterChildren = false;
                        if (property.propertyType != SerializedPropertyType.ObjectReference)
                        {
                            continue;
                        }

                        if (property.objectReferenceValue == null
                            && property.objectReferenceInstanceIDValue != 0)
                        {
                            AddIssue(
                                report,
                                "error",
                                "missing_reference",
                                gameObject,
                                component.GetType().FullName,
                                property.propertyPath,
                                "Serialized object reference is missing.");
                        }
                    }
                }
            }
        }

        private static void AddImportantComponentRecords(SceneDiagnosticsSceneReport report, List<GameObject> objects)
        {
            foreach (GameObject gameObject in objects)
            {
                foreach (Type type in ImportantComponentTypes)
                {
                    Component[] components = gameObject.GetComponents(type);
                    foreach (Component component in components)
                    {
                        if (component == null)
                        {
                            continue;
                        }

                        report.importantComponents.Add(new SceneDiagnosticsComponentRecord
                        {
                            componentType = type.FullName,
                            gameObjectPath = GetPath(gameObject),
                            activeSelf = gameObject.activeSelf,
                            activeInHierarchy = gameObject.activeInHierarchy,
                            transform = ToTransformRecord(gameObject.transform)
                        });
                    }
                }
            }
        }

        private static void CheckSnapZones(SceneDiagnosticsSceneReport report, List<GameObject> objects)
        {
            List<SimpleSnapZone> zones = FindSceneComponents<SimpleSnapZone>(objects);
            List<SnapZoneManager> managers = FindSceneComponents<SnapZoneManager>(objects);

            if (zones.Count > 0 && managers.Count == 0)
            {
                AddIssue(report, "error", "snapzone", null, typeof(SnapZoneManager).FullName, "", "Scene has SimpleSnapZone components but no SnapZoneManager.");
            }
            else if (managers.Count > 1)
            {
                AddIssue(report, "error", "snapzone", null, typeof(SnapZoneManager).FullName, "", $"Scene has {managers.Count} SnapZoneManager components.");
            }

            foreach (SimpleSnapZone zone in zones)
            {
                BoxCollider boxCollider = zone.GetComponent<BoxCollider>();
                AudioSource audioSource = zone.GetComponent<AudioSource>();
                NetworkPortIdentity port = zone.GetComponent<NetworkPortIdentity>();

                SceneDiagnosticsSnapZoneRecord record = new SceneDiagnosticsSnapZoneRecord
                {
                    gameObjectPath = GetPath(zone.gameObject),
                    activeSelf = zone.gameObject.activeSelf,
                    activeInHierarchy = zone.gameObject.activeInHierarchy,
                    hasBoxCollider = boxCollider != null,
                    boxColliderIsTrigger = boxCollider != null && boxCollider.isTrigger,
                    hasAudioSource = audioSource != null,
                    fallbackSnapTargetPath = GetPath(zone.snapTargetTransform),
                    transform = ToTransformRecord(zone.transform)
                };

                if (port == null)
                {
                    AddIssue(report, "info", "snapzone", zone.gameObject, typeof(SimpleSnapZone).FullName, "", "SimpleSnapZone is not co-located with NetworkPortIdentity.");
                }

                if (boxCollider == null)
                {
                    AddIssue(report, "warning", "snapzone", zone.gameObject, typeof(SimpleSnapZone).FullName, "BoxCollider", "SimpleSnapZone has no BoxCollider.");
                }
                else if (!boxCollider.isTrigger)
                {
                    AddIssue(report, "warning", "snapzone", zone.gameObject, typeof(SimpleSnapZone).FullName, "BoxCollider.isTrigger", "SimpleSnapZone BoxCollider is not marked as trigger.");
                }

                if (zone.allowedObjects == null || zone.allowedObjects.Count == 0)
                {
                    AddIssue(report, "warning", "snapzone", zone.gameObject, typeof(SimpleSnapZone).FullName, "allowedObjects", "SimpleSnapZone has no allowed object configurations.");
                }
                else
                {
                    for (int i = 0; i < zone.allowedObjects.Count; i++)
                    {
                        SimpleSnapZone.SnapConfig config = zone.allowedObjects[i];
                        string propertyPath = $"allowedObjects[{i}]";
                        SceneDiagnosticsSnapConfigRecord configRecord = new SceneDiagnosticsSnapConfigRecord
                        {
                            allowedType = config.allowedType.ToString(),
                            visualGhostPath = GetPath(config.visualGhost),
                            snapTargetPath = GetPath(config.snapTarget),
                            positionOffset = SceneDiagnosticsPathUtility.ToRecord(config.positionOffset),
                            rotationOffset = SceneDiagnosticsPathUtility.ToRecord(config.rotationOffset)
                        };
                        record.allowedObjects.Add(configRecord);

                        if (config.allowedType == EquipmentType.None)
                        {
                            AddIssue(report, "warning", "snapzone", zone.gameObject, typeof(SimpleSnapZone).FullName, propertyPath + ".allowedType", "SnapConfig allowedType is EquipmentType.None.");
                        }

                        Transform resolvedTarget = config.snapTarget != null
                            ? config.snapTarget
                            : config.visualGhost != null
                                ? config.visualGhost.transform
                                : zone.snapTargetTransform;

                        if (resolvedTarget == null)
                        {
                            AddIssue(report, "error", "snapzone", zone.gameObject, typeof(SimpleSnapZone).FullName, propertyPath, "SnapConfig cannot resolve a snap target from snapTarget, visualGhost, or fallback snapTargetTransform.");
                        }
                    }
                }

                report.snapZones.Add(record);
            }
        }

        private static void CheckNetworkIdentities(SceneDiagnosticsSceneReport report, List<GameObject> objects)
        {
            CheckPorts(report, objects);
            CheckDevices(report, objects);
            CheckCables(report, objects);
        }

        private static void CheckPorts(SceneDiagnosticsSceneReport report, List<GameObject> objects)
        {
            List<NetworkPortIdentity> ports = FindSceneComponents<NetworkPortIdentity>(objects);
            foreach (NetworkPortIdentity port in ports)
            {
                NetworkDeviceIdentity parentInHierarchy = port.GetComponentInParent<NetworkDeviceIdentity>();
                SimpleSnapZone zone = port.GetComponent<SimpleSnapZone>();
                string parentPath = GetPath(port.parentDevice);

                report.networkPorts.Add(new SceneDiagnosticsPortRecord
                {
                    gameObjectPath = GetPath(port.gameObject),
                    portType = port.portType.ToString(),
                    parentDevicePath = parentPath,
                    parentDeviceName = port.parentDevice != null ? port.parentDevice.deviceName : "",
                    linkedSnapZonePath = GetPath(zone)
                });

                if (zone == null)
                {
                    AddIssue(report, "warning", "network_identity", port.gameObject, typeof(NetworkPortIdentity).FullName, "SimpleSnapZone", "NetworkPortIdentity is not co-located with SimpleSnapZone.");
                }

                if (port.parentDevice == null)
                {
                    if (parentInHierarchy == null)
                    {
                        AddIssue(report, "error", "network_identity", port.gameObject, typeof(NetworkPortIdentity).FullName, "parentDevice", "NetworkPortIdentity has no parentDevice and no NetworkDeviceIdentity in its parents.");
                    }
                    else
                    {
                        AddIssue(report, "info", "network_identity", port.gameObject, typeof(NetworkPortIdentity).FullName, "parentDevice", "NetworkPortIdentity parentDevice is null but can be resolved from its parent hierarchy at runtime.");
                    }
                }
                else
                {
                    if (parentInHierarchy != null && parentInHierarchy != port.parentDevice)
                    {
                        AddIssue(report, "warning", "network_identity", port.gameObject, typeof(NetworkPortIdentity).FullName, "parentDevice", "NetworkPortIdentity parentDevice does not match the parent hierarchy.");
                    }

                    if (port.parentDevice.ports == null || !port.parentDevice.ports.Contains(port))
                    {
                        AddIssue(report, "warning", "network_identity", port.gameObject, typeof(NetworkPortIdentity).FullName, "parentDevice.ports", "NetworkPortIdentity is not registered in parentDevice.ports.");
                    }
                }
            }
        }

        private static void CheckDevices(SceneDiagnosticsSceneReport report, List<GameObject> objects)
        {
            List<NetworkDeviceIdentity> devices = FindSceneComponents<NetworkDeviceIdentity>(objects);
            foreach (NetworkDeviceIdentity device in devices)
            {
                SceneDiagnosticsDeviceRecord record = new SceneDiagnosticsDeviceRecord
                {
                    gameObjectPath = GetPath(device.gameObject),
                    deviceName = device.deviceName ?? "",
                    deviceType = device.deviceType.ToString(),
                    portCount = device.ports != null ? device.ports.Count : 0
                };

                if (string.IsNullOrWhiteSpace(device.deviceName))
                {
                    AddIssue(report, "warning", "network_identity", device.gameObject, typeof(NetworkDeviceIdentity).FullName, "deviceName", "NetworkDeviceIdentity deviceName is empty.");
                }

                if (device.deviceType == DeviceType.None)
                {
                    AddIssue(report, "warning", "network_identity", device.gameObject, typeof(NetworkDeviceIdentity).FullName, "deviceType", "NetworkDeviceIdentity deviceType is DeviceType.None.");
                }

                if (device.ports == null)
                {
                    AddIssue(report, "error", "network_identity", device.gameObject, typeof(NetworkDeviceIdentity).FullName, "ports", "NetworkDeviceIdentity ports list is null.");
                }
                else
                {
                    for (int i = 0; i < device.ports.Count; i++)
                    {
                        NetworkPortIdentity port = device.ports[i];
                        if (port == null)
                        {
                            AddIssue(report, "warning", "network_identity", device.gameObject, typeof(NetworkDeviceIdentity).FullName, $"ports[{i}]", "NetworkDeviceIdentity ports list contains a null element.");
                            continue;
                        }

                        record.portPaths.Add(GetPath(port.gameObject));
                        if (port.parentDevice != null && port.parentDevice != device)
                        {
                            AddIssue(report, "warning", "network_identity", port.gameObject, typeof(NetworkPortIdentity).FullName, "parentDevice", "Port is listed by a different NetworkDeviceIdentity than its parentDevice field.");
                        }
                    }
                }

                report.networkDevices.Add(record);
            }
        }

        private static void CheckCables(SceneDiagnosticsSceneReport report, List<GameObject> objects)
        {
            List<NetworkCableIdentity> cables = FindSceneComponents<NetworkCableIdentity>(objects);
            Dictionary<string, int> cableIdCounts = new Dictionary<string, int>();

            foreach (NetworkCableIdentity cable in cables)
            {
                string cableId = cable.cableId.ToString();
                if (!cableIdCounts.ContainsKey(cableId))
                {
                    cableIdCounts[cableId] = 0;
                }

                cableIdCounts[cableId]++;
            }

            foreach (NetworkCableIdentity cable in cables)
            {
                SceneDiagnosticsCableRecord record = new SceneDiagnosticsCableRecord
                {
                    gameObjectPath = GetPath(cable.gameObject),
                    cableId = cable.cableId.ToString(),
                    cableType = cable.cableType.ToString(),
                    plugAPath = GetPath(cable.plugA),
                    plugBPath = GetPath(cable.plugB)
                };

                if (cableIdCounts[cable.cableId.ToString()] > 1)
                {
                    AddIssue(report, "warning", "network_identity", cable.gameObject, typeof(NetworkCableIdentity).FullName, "cableId", $"CableID {cable.cableId} is duplicated in this scene.");
                }

                if (cable.plugA == null)
                {
                    AddIssue(report, "warning", "network_identity", cable.gameObject, typeof(NetworkCableIdentity).FullName, "plugA", "NetworkCableIdentity plugA is not assigned.");
                }

                if (cable.plugB == null)
                {
                    AddIssue(report, "warning", "network_identity", cable.gameObject, typeof(NetworkCableIdentity).FullName, "plugB", "NetworkCableIdentity plugB is not assigned.");
                }

                CableConnectorIdentity[] connectors = cable.GetComponentsInChildren<CableConnectorIdentity>(true);
                foreach (CableConnectorIdentity connector in connectors)
                {
                    record.connectorPaths.Add(GetPath(connector.gameObject));
                    if (connector.parentCable == null)
                    {
                        AddIssue(report, "error", "network_identity", connector.gameObject, typeof(CableConnectorIdentity).FullName, "parentCable", "CableConnectorIdentity parentCable is not assigned.");
                    }
                    else if (connector.parentCable != cable)
                    {
                        AddIssue(report, "warning", "network_identity", connector.gameObject, typeof(CableConnectorIdentity).FullName, "parentCable", "CableConnectorIdentity parentCable does not match the nearest NetworkCableIdentity.");
                    }
                }

                report.networkCables.Add(record);
            }
        }

        private static void CheckManagers(SceneDiagnosticsSceneReport report, List<GameObject> objects)
        {
            foreach (NetworkExerciseManager manager in FindSceneComponents<NetworkExerciseManager>(objects))
            {
                if (manager.allDevices == null)
                {
                    AddIssue(report, "error", "manager", manager.gameObject, typeof(NetworkExerciseManager).FullName, "allDevices", "NetworkExerciseManager allDevices list is null.");
                }
                else if (manager.allDevices.Count == 0)
                {
                    AddIssue(report, "warning", "manager", manager.gameObject, typeof(NetworkExerciseManager).FullName, "allDevices", "NetworkExerciseManager allDevices list is empty.");
                }
                else
                {
                    for (int i = 0; i < manager.allDevices.Count; i++)
                    {
                        if (manager.allDevices[i] == null)
                        {
                            AddIssue(report, "warning", "manager", manager.gameObject, typeof(NetworkExerciseManager).FullName, $"allDevices[{i}]", "NetworkExerciseManager allDevices contains a null element.");
                        }
                    }
                }

                if (manager.answerKey == null || manager.answerKey.Count == 0)
                {
                    AddIssue(report, "warning", "manager", manager.gameObject, typeof(NetworkExerciseManager).FullName, "answerKey", "NetworkExerciseManager answerKey is empty.");
                }

                CheckRequireComponent(manager, typeof(AudioSource), report);
                CheckRequireComponent(manager, typeof(NetworkConnectionScanner), report);
                CheckRequireComponent(manager, typeof(NetworkAnswerValidator), report);
                CheckRequireComponent(manager, typeof(ScenarioAnswerKeyLoader), report);
                CheckSerializedDependency<NetworkDiagramExporter>(report, objects, manager, "_diagramExporter");
                CheckSerializedDependency<AIFeedbackManager>(report, objects, manager, "_feedbackManager");
                CheckSerializedDependency<ExercisePanelController>(report, objects, manager, "_panelController");
            }

            foreach (AIHintManager manager in FindSceneComponents<AIHintManager>(objects))
            {
                CheckSerializedDependency<NetworkExerciseManager>(report, objects, manager, "_exerciseManager");
                CheckSerializedDependency<NetworkDiagramExporter>(report, objects, manager, "_diagramExporter");
            }

            foreach (AIFeedbackManager manager in FindSceneComponents<AIFeedbackManager>(objects))
            {
                CheckSerializedDependency<NetworkExerciseManager>(report, objects, manager, "_exerciseManager");
                CheckSerializedDependency<NetworkDiagramExporter>(report, objects, manager, "_diagramExporter");
            }

            foreach (ExercisePanelController controller in FindSceneComponents<ExercisePanelController>(objects))
            {
                CheckSerializedDependency<NetworkExerciseManager>(report, objects, controller, "_exerciseManager");
                CheckSerializedDependency<NetworkDiagramExporter>(report, objects, controller, "_diagramExporter");
                CheckSerializedDependency<PlantUMLRenderer>(report, objects, controller, "_diagramRenderer");
                CheckSerializedDependency<ExerciseFeedbackFlowController>(report, objects, controller, "_feedbackFlowController");
                CheckNamedSceneObjectReference(report, objects, controller, "_problemPanel", "_problemPanelName", "ProblemPanel");
                CheckNamedSceneObjectReference(report, objects, controller, "_hintFeedbackPanel", "_hintFeedbackPanelName", "AIHintPanel");
                CheckNamedSceneObjectReference(report, objects, controller, "_diagramPanel", "_diagramPanelName", "ConnectionPanel");
                CheckNamedSceneObjectReference(report, objects, controller, "_feedbackPanel", "_feedbackPanelName", "FeedBackPanel");
            }

            foreach (ExerciseFeedbackFlowController controller in FindSceneComponents<ExerciseFeedbackFlowController>(objects))
            {
                CheckSerializedDependency<AIFeedbackManager>(report, objects, controller, "_feedbackManager");
                CheckSerializedDependency<NetworkExerciseManager>(report, objects, controller, "_exerciseManager");
                CheckSerializedDependency<NetworkDiagramExporter>(report, objects, controller, "_diagramExporter");
                CheckNamedSceneObjectReference(report, objects, controller, "_feedbackPanel", null, "FeedBackPanel");
            }
        }

        private static void CheckDiagramComponents(SceneDiagnosticsSceneReport report, List<GameObject> objects)
        {
            foreach (ManualConnectionDiagram diagram in FindSceneComponents<ManualConnectionDiagram>(objects))
            {
                CheckSerializedDependency<NetworkExerciseManager>(report, objects, diagram, "_exerciseManager", "diagram");
                CheckSerializedDependency<NetworkDiagramExporter>(report, objects, diagram, "_diagramExporter", "diagram");
            }

            foreach (AnswerKeyDiagram diagram in FindSceneComponents<AnswerKeyDiagram>(objects))
            {
                CheckSerializedDependency<NetworkExerciseManager>(report, objects, diagram, "_exerciseManager", "diagram");
                CheckSerializedDependency<NetworkDiagramExporter>(report, objects, diagram, "_diagramExporter", "diagram");
            }

            foreach (RealtimeConnectionDiagram diagram in FindSceneComponents<RealtimeConnectionDiagram>(objects))
            {
                CheckSerializedDependency<NetworkExerciseManager>(report, objects, diagram, "_exerciseManager", "diagram");
                CheckSerializedDependency<NetworkDiagramExporter>(report, objects, diagram, "_diagramExporter", "diagram");
            }
        }

        private static void AddTransformSnapshots(SceneDiagnosticsSceneReport report, List<GameObject> objects)
        {
            foreach (GameObject gameObject in objects)
            {
                string primaryComponentType = GetPrimaryImportantComponentType(gameObject);
                if (string.IsNullOrEmpty(primaryComponentType))
                {
                    continue;
                }

                string hierarchyPath = SceneDiagnosticsPathUtility.GetHierarchyPath(gameObject);
                report.transformSnapshots.Add(new SceneDiagnosticsTransformSnapshot
                {
                    scenePath = report.scenePath,
                    hierarchyPath = hierarchyPath,
                    gameObjectName = gameObject.name,
                    primaryComponentType = primaryComponentType,
                    objectKey = string.Concat(report.scenePath, "|", hierarchyPath, "|", primaryComponentType),
                    activeSelf = gameObject.activeSelf,
                    activeInHierarchy = gameObject.activeInHierarchy,
                    position = SceneDiagnosticsPathUtility.ToRecord(gameObject.transform.position),
                    rotation = SceneDiagnosticsPathUtility.ToRecord(gameObject.transform.eulerAngles),
                    scale = SceneDiagnosticsPathUtility.ToRecord(gameObject.transform.localScale)
                });
            }
        }

        private static string GetPrimaryImportantComponentType(GameObject gameObject)
        {
            foreach (Type type in ImportantComponentTypes)
            {
                if (gameObject.GetComponent(type) != null)
                {
                    return type.FullName;
                }
            }

            return "";
        }

        private static void CheckRequireComponent(Component owner, Type requiredType, SceneDiagnosticsSceneReport report)
        {
            if (owner.GetComponent(requiredType) == null)
            {
                AddIssue(report, "info", "manager", owner.gameObject, owner.GetType().FullName, requiredType.Name, $"RequireComponent target is missing: {requiredType.Name}.");
            }
        }

        private static void CheckSerializedDependency<TDependency>(
            SceneDiagnosticsSceneReport report,
            List<GameObject> objects,
            Component owner,
            string fieldName,
            string category = "manager")
            where TDependency : Component
        {
            SerializedProperty property = FindProperty(owner, fieldName);
            if (property == null || property.objectReferenceValue != null)
            {
                return;
            }

            int candidateCount = FindSceneComponents<TDependency>(objects).Count;
            string severity = candidateCount == 0 ? "error" : "warning";
            string message = candidateCount == 0
                ? $"{fieldName} is not assigned and no {typeof(TDependency).Name} candidate exists in the scene."
                : $"{fieldName} is not assigned, but {candidateCount} {typeof(TDependency).Name} candidate(s) exist in the scene.";

            AddIssue(report, severity, category, owner.gameObject, owner.GetType().FullName, fieldName, message);
        }

        private static void CheckNamedSceneObjectReference(
            SceneDiagnosticsSceneReport report,
            List<GameObject> objects,
            Component owner,
            string fieldName,
            string nameFieldName,
            string fallbackName)
        {
            SerializedProperty property = FindProperty(owner, fieldName);
            if (property == null || property.objectReferenceValue != null)
            {
                return;
            }

            string expectedName = fallbackName;
            if (!string.IsNullOrEmpty(nameFieldName))
            {
                SerializedProperty nameProperty = FindProperty(owner, nameFieldName);
                if (nameProperty != null && !string.IsNullOrEmpty(nameProperty.stringValue))
                {
                    expectedName = nameProperty.stringValue;
                }
            }

            int candidateCount = CountGameObjectsNamed(objects, expectedName);
            string severity = candidateCount == 0 ? "error" : "warning";
            string message = candidateCount == 0
                ? $"{fieldName} is not assigned and no GameObject named '{expectedName}' exists in the scene."
                : $"{fieldName} is not assigned, but {candidateCount} GameObject(s) named '{expectedName}' exist in the scene.";

            AddIssue(report, severity, "manager", owner.gameObject, owner.GetType().FullName, fieldName, message);
        }

        private static SerializedProperty FindProperty(Component owner, string fieldName)
        {
            try
            {
                return new SerializedObject(owner).FindProperty(fieldName);
            }
            catch
            {
                return null;
            }
        }

        private static int CountGameObjectsNamed(List<GameObject> objects, string objectName)
        {
            int count = 0;
            foreach (GameObject gameObject in objects)
            {
                if (gameObject.name == objectName)
                {
                    count++;
                }
            }

            return count;
        }

        private static List<GameObject> GetAllSceneObjects(Scene scene)
        {
            List<GameObject> objects = new List<GameObject>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
                foreach (Transform transform in transforms)
                {
                    objects.Add(transform.gameObject);
                }
            }

            return objects;
        }

        private static List<T> FindSceneComponents<T>(List<GameObject> objects) where T : Component
        {
            List<T> components = new List<T>();
            foreach (GameObject gameObject in objects)
            {
                T[] found = gameObject.GetComponents<T>();
                foreach (T component in found)
                {
                    if (component != null)
                    {
                        components.Add(component);
                    }
                }
            }

            return components;
        }

        private static SceneDiagnosticsTransformRecord ToTransformRecord(Transform transform)
        {
            return new SceneDiagnosticsTransformRecord
            {
                position = SceneDiagnosticsPathUtility.ToRecord(transform.position),
                rotation = SceneDiagnosticsPathUtility.ToRecord(transform.eulerAngles),
                scale = SceneDiagnosticsPathUtility.ToRecord(transform.localScale)
            };
        }

        private static string GetPath(Component component)
        {
            return component != null ? GetPath(component.gameObject) : "";
        }

        private static string GetPath(GameObject gameObject)
        {
            return gameObject != null ? SceneDiagnosticsPathUtility.GetHierarchyPath(gameObject) : "";
        }

        private static string GetPath(Transform transform)
        {
            return transform != null ? SceneDiagnosticsPathUtility.GetHierarchyPath(transform) : "";
        }

        private static void AddIssue(
            SceneDiagnosticsSceneReport report,
            string severity,
            string category,
            GameObject gameObject,
            string componentType,
            string propertyPath,
            string message)
        {
            report.issues.Add(new SceneDiagnosticsIssue
            {
                severity = severity,
                category = category,
                scenePath = report.scenePath,
                gameObjectPath = GetPath(gameObject),
                componentType = componentType ?? "",
                propertyPath = propertyPath ?? "",
                message = message ?? ""
            });
        }
    }
}
