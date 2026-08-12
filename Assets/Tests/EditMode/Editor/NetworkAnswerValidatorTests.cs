using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class NetworkAnswerValidatorTests
{
    private readonly List<GameObject> createdObjects = new List<GameObject>();
    private Type validatorType;
    private Type networkExerciseManagerType;
    private Type targetConnectionType;
    private Type currentConnectionType;
    private Type networkDeviceIdentityType;
    private Type networkPortIdentityType;
    private Type scenarioAnswerKeyLoaderType;
    private Type scenarioDataType;
    private Type deviceTypeType;
    private Type portTypeType;
    private Type cableTypeType;

    [SetUp]
    public void SetUp()
    {
        validatorType = FindType("TryAR.ExerciseManage.NetworkAnswerValidator");
        networkExerciseManagerType = FindType("NetworkExerciseManager");
        targetConnectionType = FindNestedType(networkExerciseManagerType, "TargetConnection");
        currentConnectionType = FindNestedType(networkExerciseManagerType, "CurrentConnection");
        networkDeviceIdentityType = FindType("NetworkDeviceIdentity");
        networkPortIdentityType = FindType("NetworkPortIdentity");
        scenarioAnswerKeyLoaderType = FindType("TryAR.ExerciseManage.ScenarioAnswerKeyLoader");
        scenarioDataType = FindType("TryAR.ExerciseManage.ScenarioData");
        deviceTypeType = FindType("DeviceType");
        portTypeType = FindType("PortType");
        cableTypeType = FindType("CableType");
    }

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject createdObject in createdObjects)
        {
            if (createdObject != null)
            {
                UnityEngine.Object.DestroyImmediate(createdObject);
            }
        }

        createdObjects.Clear();
    }

    [Test]
    public void Validate_ReturnsFalse_WhenAnswerKeyIsNull()
    {
        Component validator = CreateValidator();

        bool result = InvokeValidate(validator, null, CreateCurrentConnectionList());

        Assert.IsFalse(result);
    }

    [Test]
    public void Validate_ReturnsFalse_WhenCurrentConnectionsIsNull()
    {
        Component validator = CreateValidator();

        bool result = InvokeValidate(validator, CreateTargetConnectionList(), null);

        Assert.IsFalse(result);
    }

    [Test]
    public void Validate_ReturnsFalse_WhenAnswerKeyIsEmpty()
    {
        Component validator = CreateValidator();

        bool result = InvokeValidate(validator, CreateTargetConnectionList(), CreateCurrentConnectionList());

        Assert.IsFalse(result);
    }

    [Test]
    public void Validate_ReturnsTrue_WhenConnectionMatchesAnswerKey()
    {
        Component validator = CreateValidator();
        Component routerLan = CreatePort("Router", "LAN1");
        Component pcLan = CreatePort("PC", "LAN1");

        bool result = InvokeValidate(
            validator,
            CreateTargetConnectionList(CreateTarget("Router", "LAN1", "PC", "LAN1", "LAN")),
            CreateCurrentConnectionList(CreateCurrent(routerLan, pcLan, "LAN")));

        Assert.IsTrue(result);
    }

    [Test]
    public void Validate_ReturnsTrue_WhenConnectionMatchesInReverseDirection()
    {
        Component validator = CreateValidator();
        Component routerLan = CreatePort("Router", "LAN1");
        Component pcLan = CreatePort("PC", "LAN1");

        bool result = InvokeValidate(
            validator,
            CreateTargetConnectionList(CreateTarget("Router", "LAN1", "PC", "LAN1", "LAN")),
            CreateCurrentConnectionList(CreateCurrent(pcLan, routerLan, "LAN")));

        Assert.IsTrue(result);
    }

    [Test]
    public void Validate_ReturnsFalse_WhenCableTypeDoesNotMatch()
    {
        Component validator = CreateValidator();
        Component routerLan = CreatePort("Router", "LAN1");
        Component pcLan = CreatePort("PC", "LAN1");

        bool result = InvokeValidate(
            validator,
            CreateTargetConnectionList(CreateTarget("Router", "LAN1", "PC", "LAN1", "LAN")),
            CreateCurrentConnectionList(CreateCurrent(routerLan, pcLan, "Optical")));

        Assert.IsFalse(result);
    }

    [Test]
    public void Validate_ReturnsFalse_WhenARequiredConnectionIsMissing()
    {
        Component validator = CreateValidator();
        Component onuUni = CreatePort("ONU", "UNI");
        Component routerWan = CreatePort("Router", "WAN");

        bool result = InvokeValidate(
            validator,
            CreateTargetConnectionList(
                CreateTarget("ONU", "UNI", "Router", "WAN", "LAN"),
                CreateTarget("Router", "LAN1", "PC", "LAN1", "LAN")),
            CreateCurrentConnectionList(CreateCurrent(onuUni, routerWan, "LAN")));

        Assert.IsFalse(result);
    }

    [Test]
    public void CountCorrectConnections_ReturnsNumberOfMatchingTargets()
    {
        Component validator = CreateValidator();
        Component onuUni = CreatePort("ONU", "UNI");
        Component routerWan = CreatePort("Router", "WAN");
        Component routerLan = CreatePort("Router", "LAN1");
        Component pcLan = CreatePort("PC", "LAN1");

        int result = InvokeCountCorrectConnections(
            validator,
            CreateTargetConnectionList(
                CreateTarget("ONU", "UNI", "Router", "WAN", "LAN"),
                CreateTarget("Router", "LAN1", "PC", "LAN1", "LAN")),
            CreateCurrentConnectionList(
                CreateCurrent(onuUni, routerWan, "LAN"),
                CreateCurrent(routerLan, pcLan, "Optical")));

        Assert.AreEqual(1, result);
    }

    [Test]
    public void CountCorrectConnections_ReturnsZero_WhenInputsAreNull()
    {
        Component validator = CreateValidator();

        Assert.AreEqual(0, InvokeCountCorrectConnections(validator, null, CreateCurrentConnectionList()));
        Assert.AreEqual(0, InvokeCountCorrectConnections(validator, CreateTargetConnectionList(), null));
    }

    [Test]
    public void ScenarioAnswerKeyLoader_KeepsDefaultAnswerKey_WhenScenarioProducesNoConnections()
    {
        Component loader = CreateScenarioAnswerKeyLoader();
        ScriptableObject scenario = ScriptableObject.CreateInstance(scenarioDataType);
        SetField(scenario, "ScenarioName", "Empty Scenario");

        object answerKey = CreateTargetConnectionList(CreateTarget("Router", "LAN1", "PC", "LAN1", "LAN"));
        object loadedAnswerKey = CreateTargetConnectionList();

        InvokeApplyLoadedAnswerKey(loader, scenario, answerKey, loadedAnswerKey, "legacy");

        Assert.AreEqual(1, ((IList)answerKey).Count);
        UnityEngine.Object.DestroyImmediate(scenario);
    }

    [Test]
    public void GetConnectionErrorType_ReturnsWrongDevicePair_WhenCableAndOneEndpointMatch()
    {
        Component validator = CreateValidator();
        Component scOptical = CreatePort("SC", "OpticalFiber");
        Component routerWan = CreatePort("Router", "WAN");

        string result = InvokeGetConnectionErrorType(
            validator,
            CreateTargetConnectionList(CreateTarget("SC", "OpticalFiber", "ONU", "OpticalFiber", "Optical")),
            CreateCurrent(scOptical, routerWan, "Optical"));

        Assert.AreEqual("wrong_device_pair", result);
    }

    [TestCase("SC", "OpticalFiber", "ONU", "OpticalFiber", "Optical", "Router", "WAN", "connection.sc_onu")]
    [TestCase("ONU", "UNI", "Router", "WAN", "LAN", "PC", "LAN1", "connection.onu_router")]
    [TestCase("Router", "LAN1", "PC", "LAN1", "LAN", "ONU", "UNI", "connection.router_pc")]
    public void NetworkExerciseManager_MapsWrongDevicePairToClosestTargetConnectionConcept(
        string targetDevice1,
        string targetPort1,
        string targetDevice2,
        string targetPort2,
        string cableType,
        string wrongDevice,
        string wrongPort,
        string expectedConceptId)
    {
        Component manager = CreateNetworkExerciseManager();
        Component matchedPort = CreatePort(targetDevice1, targetPort1);
        Component wrongPartnerPort = CreatePort(wrongDevice, wrongPort);

        SetField(
            manager,
            "answerKey",
            CreateTargetConnectionList(CreateTarget(targetDevice1, targetPort1, targetDevice2, targetPort2, cableType)));

        string result = InvokeGetRelatedConceptId(
            manager,
            "wrong_device_pair",
            CreateCurrent(matchedPort, wrongPartnerPort, cableType));

        Assert.AreEqual(expectedConceptId, result);
    }

    private Component CreateValidator()
    {
        GameObject gameObject = new GameObject("NetworkAnswerValidator");
        createdObjects.Add(gameObject);
        return gameObject.AddComponent(validatorType);
    }

    private Component CreateNetworkExerciseManager()
    {
        GameObject gameObject = new GameObject("NetworkExerciseManager");
        createdObjects.Add(gameObject);
        return gameObject.AddComponent(networkExerciseManagerType);
    }

    private Component CreateScenarioAnswerKeyLoader()
    {
        GameObject gameObject = new GameObject("ScenarioAnswerKeyLoader");
        createdObjects.Add(gameObject);
        return gameObject.AddComponent(scenarioAnswerKeyLoaderType);
    }

    private Component CreatePort(string deviceTypeName, string portTypeName)
    {
        GameObject deviceObject = new GameObject($"{deviceTypeName}_Device");
        createdObjects.Add(deviceObject);

        Component device = deviceObject.AddComponent(networkDeviceIdentityType);
        SetField(device, "deviceType", EnumValue(deviceTypeType, deviceTypeName));
        SetField(device, "deviceName", deviceTypeName);

        GameObject portObject = new GameObject($"{deviceTypeName}_{portTypeName}_Port");
        portObject.transform.SetParent(deviceObject.transform);
        createdObjects.Add(portObject);

        Component port = portObject.AddComponent(networkPortIdentityType);
        SetField(port, "parentDevice", device);
        SetField(port, "portType", EnumValue(portTypeType, portTypeName));
        return port;
    }

    private object CreateTarget(
        string device1,
        string port1,
        string device2,
        string port2,
        string cableType)
    {
        object target = Activator.CreateInstance(targetConnectionType);
        SetField(target, "device1", EnumValue(deviceTypeType, device1));
        SetField(target, "port1", EnumValue(portTypeType, port1));
        SetField(target, "device2", EnumValue(deviceTypeType, device2));
        SetField(target, "port2", EnumValue(portTypeType, port2));
        SetField(target, "cableType", EnumValue(cableTypeType, cableType));
        return target;
    }

    private object CreateCurrent(Component portA, Component portB, string cableType)
    {
        object current = Activator.CreateInstance(currentConnectionType);
        SetField(current, "portA", portA);
        SetField(current, "portB", portB);
        SetField(current, "cableType", EnumValue(cableTypeType, cableType));
        return current;
    }

    private object CreateTargetConnectionList(params object[] targets)
    {
        return CreateList(targetConnectionType, targets);
    }

    private object CreateCurrentConnectionList(params object[] connections)
    {
        return CreateList(currentConnectionType, connections);
    }

    private static object CreateList(Type itemType, IEnumerable<object> values)
    {
        IList list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(itemType));
        foreach (object value in values)
        {
            list.Add(value);
        }

        return list;
    }

    private bool InvokeValidate(Component validator, object answerKey, object currentConnections)
    {
        return (bool)validatorType
            .GetMethod("Validate")
            .Invoke(validator, new[] { answerKey, currentConnections });
    }

    private int InvokeCountCorrectConnections(Component validator, object answerKey, object currentConnections)
    {
        return (int)validatorType
            .GetMethod("CountCorrectConnections")
            .Invoke(validator, new[] { answerKey, currentConnections });
    }

    private string InvokeGetConnectionErrorType(Component validator, object answerKey, object currentConnection)
    {
        return (string)validatorType
            .GetMethod("GetConnectionErrorType")
            .Invoke(validator, new[] { answerKey, currentConnection });
    }

    private string InvokeGetRelatedConceptId(Component manager, string errorType, object currentConnection)
    {
        MethodInfo method = networkExerciseManagerType.GetMethod(
            "GetRelatedConceptId",
            BindingFlags.Instance | BindingFlags.NonPublic,
            null,
            new[] { typeof(string), currentConnectionType },
            null);

        Assert.NotNull(method, "GetRelatedConceptId(string, CurrentConnection) was not found.");
        return (string)method.Invoke(manager, new[] { errorType, currentConnection });
    }

    private void InvokeApplyLoadedAnswerKey(Component loader, object scenario, object answerKey, object loadedAnswerKey, string sourceLabel)
    {
        MethodInfo method = scenarioAnswerKeyLoaderType.GetMethod(
            "ApplyLoadedAnswerKey",
            BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.NotNull(method, "ApplyLoadedAnswerKey was not found.");
        method.Invoke(loader, new[] { scenario, answerKey, loadedAnswerKey, sourceLabel });
    }

    private static void SetField(object target, string name, object value)
    {
        FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        Assert.NotNull(field, $"Field '{name}' was not found on {target.GetType().FullName}.");
        field.SetValue(target, value);
    }

    private static object EnumValue(Type enumType, string name)
    {
        return Enum.Parse(enumType, name);
    }

    private static Type FindType(string fullName)
    {
        Type type = AppDomain.CurrentDomain
            .GetAssemblies()
            .Select(assembly => assembly.GetType(fullName))
            .FirstOrDefault(candidate => candidate != null);

        Assert.NotNull(type, $"Type '{fullName}' was not found.");
        return type;
    }

    private static Type FindNestedType(Type declaringType, string name)
    {
        Type type = declaringType.GetNestedType(name, BindingFlags.Public | BindingFlags.NonPublic);
        Assert.NotNull(type, $"Nested type '{name}' was not found on {declaringType.FullName}.");
        return type;
    }
}
