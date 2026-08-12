using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// NetworkDiagramExporter の PlantUML 出力のゴールデン（スナップショット）テスト。
/// この出力は接続図の UI 表示と AI ヒント/フィードバックのプロンプトの両方に使われる（CLAUDE.md §2）。
/// RED になったら出力形式の変更が意図したものか必ず確認すること。意図した変更であれば、
/// 本ファイルの期待値を新出力に合わせて更新してよい（更新理由をコミットメッセージに書く）。
/// </summary>
public class NetworkDiagramExporterGoldenTests
{
    private const string GoldenHeader =
        "@startuml\n" +
        "scale max 400x300\n" +
        "left to right direction\n" +
        "skinparam backgroundColor white\n" +
        "skinparam shadowing false\n" +
        "skinparam defaultFontName Arial\n" +
        "skinparam defaultFontColor black\n" +
        "skinparam ArrowColor black\n" +
        "skinparam linetype ortho\n" +
        "skinparam nodesep 35\n" +
        "skinparam ranksep 30\n" +
        "skinparam defaultFontSize 16\n" +
        "skinparam rectangleFontSize 16\n" +
        "skinparam rectangle {\n" +
        "  BackgroundColor white\n" +
        "  BorderColor black\n" +
        "  FontColor black\n" +
        "}\n" +
        "\n";

    private GameObject _exporterObject;
    private object _exporter;
    private MethodInfo _getAnswerKeyMethod;
    private MethodInfo _getPlantUmlMethod;
    private readonly List<GameObject> _createdObjects = new List<GameObject>();

    [SetUp]
    public void SetUp()
    {
        Type exporterType = FindType("TryAR.PlantUML.NetworkDiagramExporter");
        _exporterObject = Track(new GameObject("ExporterUnderTest"));
        _exporter = _exporterObject.AddComponent(exporterType);
        _getAnswerKeyMethod = exporterType.GetMethod("GetAnswerKeyPlantUMLCode");
        _getPlantUmlMethod = exporterType.GetMethod("GetPlantUMLCode");

        Assert.NotNull(_getAnswerKeyMethod);
        Assert.NotNull(_getPlantUmlMethod);
    }

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in _createdObjects)
        {
            if (go != null)
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        _createdObjects.Clear();
    }

    [Test]
    public void GetAnswerKeyPlantUMLCode_StandardHomeNetwork_MatchesGolden()
    {
        // 家庭内ネットワークの標準正解: SC—ONU(光) / ONU—Router WAN(LAN) / Router LAN1—PC(LAN)
        IList answerKey = MakeList("NetworkExerciseManager+TargetConnection");
        answerKey.Add(CreateTargetConnection("SC", "OpticalFiber", "ONU", "OpticalFiber", "Optical"));
        answerKey.Add(CreateTargetConnection("ONU", "UNI", "Router", "WAN", "LAN"));
        answerKey.Add(CreateTargetConnection("Router", "LAN1", "PC", "LAN1", "LAN"));

        string actual = (string)_getAnswerKeyMethod.Invoke(_exporter, new object[] { answerKey });

        string expected =
            GoldenHeader +
            "object \"SC\" as SC {\n" +
            "  Ports = Optical\n" +
            "}\n" +
            "object \"ONU\" as ONU {\n" +
            "  Ports = Optical, UNI\n" +
            "}\n" +
            "object \"Router\" as Router {\n" +
            "  Ports = WAN, LAN1-LAN3\n" +
            "}\n" +
            "object \"PC\" as PC {\n" +
            "  Ports = LAN\n" +
            "}\n" +
            "\n" +
            "SC -- ONU : Optical - Optical / Optical\n" +
            "ONU -- Router : UNI - WAN / LAN\n" +
            "Router -- PC : LAN1 - LAN1 / LAN\n" +
            "@enduml\n";

        Assert.AreEqual(expected, Normalize(actual));
    }

    [Test]
    public void GetAnswerKeyPlantUMLCode_EmptyAnswerKey_ReturnsNoDataComment()
    {
        IList answerKey = MakeList("NetworkExerciseManager+TargetConnection");

        string actual = (string)_getAnswerKeyMethod.Invoke(_exporter, new object[] { answerKey });

        Assert.AreEqual("// No answer key data.", actual);
    }

    [Test]
    public void GetPlantUMLCode_SingleConnection_MatchesGolden()
    {
        object onuDevice = CreateDevice("ONU", "ONU");
        object routerDevice = CreateDevice("Wi-FiRouter", "Router");
        object onuPort = CreatePort(onuDevice, "UNI");
        object routerPort = CreatePort(routerDevice, "WAN");

        IList devices = MakeList("NetworkDeviceIdentity");
        devices.Add(onuDevice);
        devices.Add(routerDevice);

        IList connections = MakeList("NetworkExerciseManager+CurrentConnection");
        connections.Add(CreateCurrentConnection(onuPort, routerPort, "LAN"));

        string actual = (string)_getPlantUmlMethod.Invoke(_exporter, new object[] { devices, connections });

        string expected =
            GoldenHeader +
            "object \"ONU\" as ONU {\n" +
            "  Ports = Optical, UNI\n" +
            "}\n" +
            "object \"Wi-FiRouter\" as Wi_FiRouter {\n" +
            "  Ports = WAN, LAN1-LAN3\n" +
            "}\n" +
            "\n" +
            "ONU -- Wi_FiRouter : UNI - WAN / LAN\n" +
            "@enduml\n";

        Assert.AreEqual(expected, Normalize(actual));
    }

    [Test]
    public void GetPlantUMLCode_NoConnections_ShowsNoConnectionsNote()
    {
        object onuDevice = CreateDevice("ONU", "ONU");
        IList devices = MakeList("NetworkDeviceIdentity");
        devices.Add(onuDevice);

        IList connections = MakeList("NetworkExerciseManager+CurrentConnection");

        string actual = (string)_getPlantUmlMethod.Invoke(_exporter, new object[] { devices, connections });

        string expected =
            GoldenHeader +
            "object \"ONU\" as ONU {\n" +
            "  Ports = Optical, UNI\n" +
            "}\n" +
            "\n" +
            "note as N1\n" +
            "  No connections\n" +
            "end note\n" +
            "@enduml\n";

        Assert.AreEqual(expected, Normalize(actual));
    }

    #region Helpers

    private static string Normalize(string text)
    {
        return text.Replace("\r\n", "\n");
    }

    private GameObject Track(GameObject go)
    {
        _createdObjects.Add(go);
        return go;
    }

    private object CreateDevice(string deviceName, string deviceTypeName)
    {
        Type deviceType = FindType("NetworkDeviceIdentity");
        GameObject go = Track(new GameObject(deviceName));
        object identity = go.AddComponent(deviceType);
        deviceType.GetField("deviceName").SetValue(identity, deviceName);
        deviceType.GetField("deviceType").SetValue(identity, ParseEnum("DeviceType", deviceTypeName));
        return identity;
    }

    private object CreatePort(object parentDevice, string portTypeName)
    {
        Type portType = FindType("NetworkPortIdentity");
        GameObject go = ((Component)parentDevice).gameObject;
        object port = go.AddComponent(portType);
        portType.GetField("parentDevice").SetValue(port, parentDevice);
        portType.GetField("portType").SetValue(port, ParseEnum("PortType", portTypeName));
        return port;
    }

    private static object CreateTargetConnection(
        string device1, string port1, string device2, string port2, string cable)
    {
        Type type = FindType("NetworkExerciseManager+TargetConnection");
        object conn = Activator.CreateInstance(type);
        type.GetField("device1").SetValue(conn, ParseEnum("DeviceType", device1));
        type.GetField("port1").SetValue(conn, ParseEnum("PortType", port1));
        type.GetField("device2").SetValue(conn, ParseEnum("DeviceType", device2));
        type.GetField("port2").SetValue(conn, ParseEnum("PortType", port2));
        type.GetField("cableType").SetValue(conn, ParseEnum("CableType", cable));
        return conn;
    }

    private static object CreateCurrentConnection(object portA, object portB, string cable)
    {
        Type type = FindType("NetworkExerciseManager+CurrentConnection");
        object conn = Activator.CreateInstance(type);
        type.GetField("portA").SetValue(conn, portA);
        type.GetField("portB").SetValue(conn, portB);
        type.GetField("cableType").SetValue(conn, ParseEnum("CableType", cable));
        return conn;
    }

    private static object ParseEnum(string enumTypeName, string valueName)
    {
        return Enum.Parse(FindType(enumTypeName), valueName);
    }

    private static IList MakeList(string elementTypeName)
    {
        Type elementType = FindType(elementTypeName);
        return (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(elementType));
    }

    private static Type FindType(string fullName)
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type type = assembly.GetType(fullName);
            if (type != null)
            {
                return type;
            }
        }

        Assert.Fail($"型 {fullName} が見つかりません。");
        return null;
    }

    #endregion
}
