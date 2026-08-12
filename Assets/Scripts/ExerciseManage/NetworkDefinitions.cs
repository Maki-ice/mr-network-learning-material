using System;
using UnityEngine;

// ケーブルの種類
public enum CableType
{
    LAN,
    Optical
}

// ケーブルの個体ID
public enum CableID
{
    Cable_01,
    Cable_02,
    Cable_03,
    Cable_04,
    Cable_05,
    Cable_06
}

// 接続判定後の分析CSVで使う誤接続タイプ
public static class ConnectionErrorTypes
{
    public const string WrongCableType = "wrong_cable_type";
    public const string WrongRouterPort = "wrong_router_port";
    public const string WrongDevicePair = "wrong_device_pair";
    public const string MissingConnection = "missing_connection";
    public const string ExtraConnection = "extra_connection";
    public const string PartialConnection = "partial_connection";
}

// 6月10日検証の分析CSVで使う概念ID
public static class ConnectionConceptIds
{
    public const string DeviceOnuRole = "device.onu_role";
    public const string DeviceRouterRole = "device.router_role";
    public const string CableOpticalRole = "cable.optical_role";
    public const string CableLanRole = "cable.lan_role";
    public const string PortRouterWan = "port.router_wan";
    public const string PortRouterLan = "port.router_lan";
    public const string ConnectionScOnu = "connection.sc_onu";
    public const string ConnectionOnuRouter = "connection.onu_router";
    public const string ConnectionRouterPc = "connection.router_pc";
    public const string TopologyBasicHomeNetwork = "topology.basic_home_network";
}

public sealed class ConnectionConceptDefinition
{
    public ConnectionConceptDefinition(string conceptId, string label)
    {
        ConceptId = conceptId;
        Label = label;
    }

    public string ConceptId { get; private set; }
    public string Label { get; private set; }
}

public sealed class ConnectionErrorConceptRule
{
    public ConnectionErrorConceptRule(string ruleId, string errorType, string relatedConceptId, string note)
    {
        RuleId = ruleId;
        ErrorType = errorType;
        RelatedConceptId = relatedConceptId;
        Note = note;
    }

    public string RuleId { get; private set; }
    public string ErrorType { get; private set; }
    public string RelatedConceptId { get; private set; }
    public string Note { get; private set; }
}

// 誤接続タイプから主概念IDへ引くための実装用マスタ
public static class ConnectionErrorConceptMap
{
    public static readonly ConnectionConceptDefinition[] ConceptDefinitions =
    {
        new ConnectionConceptDefinition(ConnectionConceptIds.DeviceOnuRole, "ONU role"),
        new ConnectionConceptDefinition(ConnectionConceptIds.DeviceRouterRole, "Router role"),
        new ConnectionConceptDefinition(ConnectionConceptIds.CableOpticalRole, "Optical fiber role"),
        new ConnectionConceptDefinition(ConnectionConceptIds.CableLanRole, "LAN cable role"),
        new ConnectionConceptDefinition(ConnectionConceptIds.PortRouterWan, "Router WAN port"),
        new ConnectionConceptDefinition(ConnectionConceptIds.PortRouterLan, "Router LAN port"),
        new ConnectionConceptDefinition(ConnectionConceptIds.ConnectionScOnu, "SC to ONU connection"),
        new ConnectionConceptDefinition(ConnectionConceptIds.ConnectionOnuRouter, "ONU to router connection"),
        new ConnectionConceptDefinition(ConnectionConceptIds.ConnectionRouterPc, "Router to PC connection"),
        new ConnectionConceptDefinition(ConnectionConceptIds.TopologyBasicHomeNetwork, "Basic home network topology")
    };

    public static readonly string[] AllowedConceptIds =
    {
        ConnectionConceptIds.DeviceOnuRole,
        ConnectionConceptIds.DeviceRouterRole,
        ConnectionConceptIds.CableOpticalRole,
        ConnectionConceptIds.CableLanRole,
        ConnectionConceptIds.PortRouterWan,
        ConnectionConceptIds.PortRouterLan,
        ConnectionConceptIds.ConnectionScOnu,
        ConnectionConceptIds.ConnectionOnuRouter,
        ConnectionConceptIds.ConnectionRouterPc,
        ConnectionConceptIds.TopologyBasicHomeNetwork
    };

    public static readonly ConnectionErrorConceptRule[] Rules =
    {
        new ConnectionErrorConceptRule(
            "sc_onu_lan_cable",
            ConnectionErrorTypes.WrongCableType,
            ConnectionConceptIds.CableOpticalRole,
            "SC-ONU uses a LAN cable"),
        new ConnectionErrorConceptRule(
            "lan_segment_optical_cable",
            ConnectionErrorTypes.WrongCableType,
            ConnectionConceptIds.CableLanRole,
            "ONU, router, or PC segment uses optical fiber"),
        new ConnectionErrorConceptRule(
            "onu_to_router_lan_port",
            ConnectionErrorTypes.WrongRouterPort,
            ConnectionConceptIds.PortRouterWan,
            "ONU connects to router LAN side"),
        new ConnectionErrorConceptRule(
            "pc_to_router_wan_port",
            ConnectionErrorTypes.WrongRouterPort,
            ConnectionConceptIds.PortRouterLan,
            "PC connects to router WAN side"),
        new ConnectionErrorConceptRule(
            "wrong_device_pair_sc_onu",
            ConnectionErrorTypes.WrongDevicePair,
            ConnectionConceptIds.ConnectionScOnu,
            "Wrong partner near the SC-ONU target connection"),
        new ConnectionErrorConceptRule(
            "wrong_device_pair_onu_router",
            ConnectionErrorTypes.WrongDevicePair,
            ConnectionConceptIds.ConnectionOnuRouter,
            "Wrong partner near the ONU-router target connection"),
        new ConnectionErrorConceptRule(
            "wrong_device_pair_router_pc",
            ConnectionErrorTypes.WrongDevicePair,
            ConnectionConceptIds.ConnectionRouterPc,
            "Wrong partner near the router-PC target connection"),
        new ConnectionErrorConceptRule(
            "missing_sc_onu",
            ConnectionErrorTypes.MissingConnection,
            ConnectionConceptIds.ConnectionScOnu,
            "SC-ONU target connection is missing"),
        new ConnectionErrorConceptRule(
            "missing_onu_router",
            ConnectionErrorTypes.MissingConnection,
            ConnectionConceptIds.ConnectionOnuRouter,
            "ONU-router target connection is missing"),
        new ConnectionErrorConceptRule(
            "missing_router_pc",
            ConnectionErrorTypes.MissingConnection,
            ConnectionConceptIds.ConnectionRouterPc,
            "Router-PC target connection is missing"),
        new ConnectionErrorConceptRule(
            "extra_connection",
            ConnectionErrorTypes.ExtraConnection,
            ConnectionConceptIds.TopologyBasicHomeNetwork,
            "Extra connection exists"),
        new ConnectionErrorConceptRule(
            "partial_connection",
            ConnectionErrorTypes.PartialConnection,
            ConnectionConceptIds.TopologyBasicHomeNetwork,
            "Only one side is connected")
    };

    public static string GetDefaultConceptId(string errorType)
    {
        switch (errorType)
        {
            case ConnectionErrorTypes.WrongCableType:
                return ConnectionConceptIds.CableLanRole;
            case ConnectionErrorTypes.WrongRouterPort:
                return ConnectionConceptIds.PortRouterWan;
            case ConnectionErrorTypes.WrongDevicePair:
            case ConnectionErrorTypes.MissingConnection:
            case ConnectionErrorTypes.ExtraConnection:
            case ConnectionErrorTypes.PartialConnection:
                return ConnectionConceptIds.TopologyBasicHomeNetwork;
            default:
                return "";
        }
    }

    public static string GetConceptId(string ruleId)
    {
        if (string.IsNullOrEmpty(ruleId))
        {
            return "";
        }

        foreach (ConnectionErrorConceptRule rule in Rules)
        {
            if (rule.RuleId == ruleId)
            {
                return rule.RelatedConceptId;
            }
        }

        return "";
    }

    public static bool IsAllowedConceptId(string conceptId)
    {
        return Array.IndexOf(AllowedConceptIds, conceptId) >= 0;
    }
}

// デバイスの種類
public enum DeviceType
{
    None,
    SC,
    ONU,
    Router,
    PC,
    FiberCable,
    LANCable
}

// ポートの種類
public enum PortType
{
    None,
    OpticalFiber, // 光回線
    UNI,          // ONUの出力
    WAN,          // ルーターの入力
    LAN1,
    LAN2,
    LAN3
}
