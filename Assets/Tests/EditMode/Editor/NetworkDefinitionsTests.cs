using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

public class NetworkDefinitionsTests
{
    [Test]
    public void ConnectionErrorTypes_MatchValidationLogSpecValues()
    {
        Type connectionErrorTypes = FindType("ConnectionErrorTypes");

        Assert.AreEqual("wrong_cable_type", GetConstant(connectionErrorTypes, "WrongCableType"));
        Assert.AreEqual("wrong_router_port", GetConstant(connectionErrorTypes, "WrongRouterPort"));
        Assert.AreEqual("wrong_device_pair", GetConstant(connectionErrorTypes, "WrongDevicePair"));
        Assert.AreEqual("missing_connection", GetConstant(connectionErrorTypes, "MissingConnection"));
        Assert.AreEqual("extra_connection", GetConstant(connectionErrorTypes, "ExtraConnection"));
        Assert.AreEqual("partial_connection", GetConstant(connectionErrorTypes, "PartialConnection"));
    }

    [Test]
    public void ConnectionConceptIds_MatchValidationScheduleTargetConcepts()
    {
        Type conceptIds = FindType("ConnectionConceptIds");

        Assert.AreEqual("device.onu_role", GetConstant(conceptIds, "DeviceOnuRole"));
        Assert.AreEqual("device.router_role", GetConstant(conceptIds, "DeviceRouterRole"));
        Assert.AreEqual("cable.optical_role", GetConstant(conceptIds, "CableOpticalRole"));
        Assert.AreEqual("cable.lan_role", GetConstant(conceptIds, "CableLanRole"));
        Assert.AreEqual("port.router_wan", GetConstant(conceptIds, "PortRouterWan"));
        Assert.AreEqual("port.router_lan", GetConstant(conceptIds, "PortRouterLan"));
        Assert.AreEqual("connection.sc_onu", GetConstant(conceptIds, "ConnectionScOnu"));
        Assert.AreEqual("connection.onu_router", GetConstant(conceptIds, "ConnectionOnuRouter"));
        Assert.AreEqual("connection.router_pc", GetConstant(conceptIds, "ConnectionRouterPc"));
        Assert.AreEqual("topology.basic_home_network", GetConstant(conceptIds, "TopologyBasicHomeNetwork"));
    }

    [Test]
    public void ConnectionErrorConceptMap_ConceptDefinitionsCoverTargetConcepts()
    {
        Type conceptMap = FindType("ConnectionErrorConceptMap");
        IEnumerable definitions = (IEnumerable)conceptMap.GetField("ConceptDefinitions").GetValue(null);
        string[] conceptIds = definitions
            .Cast<object>()
            .Select(definition => GetStringProperty(definition, "ConceptId"))
            .ToArray();

        CollectionAssert.AreEquivalent(
            new[]
            {
                "device.onu_role",
                "device.router_role",
                "cable.optical_role",
                "cable.lan_role",
                "port.router_wan",
                "port.router_lan",
                "connection.sc_onu",
                "connection.onu_router",
                "connection.router_pc",
                "topology.basic_home_network"
            },
            conceptIds);
    }

    [TestCase("WrongCableType", "cable.lan_role")]
    [TestCase("WrongRouterPort", "port.router_wan")]
    [TestCase("WrongDevicePair", "topology.basic_home_network")]
    [TestCase("MissingConnection", "topology.basic_home_network")]
    [TestCase("ExtraConnection", "topology.basic_home_network")]
    [TestCase("PartialConnection", "topology.basic_home_network")]
    public void ConnectionErrorConceptMap_ReturnsScheduleDefaultConcepts(
        string errorTypeConstantName,
        string expectedConceptId)
    {
        Type connectionErrorTypes = FindType("ConnectionErrorTypes");
        Type conceptMap = FindType("ConnectionErrorConceptMap");
        string errorType = GetConstant(connectionErrorTypes, errorTypeConstantName);

        string result = (string)conceptMap
            .GetMethod("GetDefaultConceptId", BindingFlags.Public | BindingFlags.Static)
            .Invoke(null, new object[] { errorType });

        Assert.AreEqual(expectedConceptId, result);
    }

    [TestCase("sc_onu_lan_cable", "wrong_cable_type", "cable.optical_role")]
    [TestCase("lan_segment_optical_cable", "wrong_cable_type", "cable.lan_role")]
    [TestCase("onu_to_router_lan_port", "wrong_router_port", "port.router_wan")]
    [TestCase("pc_to_router_wan_port", "wrong_router_port", "port.router_lan")]
    [TestCase("wrong_device_pair_sc_onu", "wrong_device_pair", "connection.sc_onu")]
    [TestCase("wrong_device_pair_onu_router", "wrong_device_pair", "connection.onu_router")]
    [TestCase("wrong_device_pair_router_pc", "wrong_device_pair", "connection.router_pc")]
    [TestCase("missing_sc_onu", "missing_connection", "connection.sc_onu")]
    [TestCase("missing_onu_router", "missing_connection", "connection.onu_router")]
    [TestCase("missing_router_pc", "missing_connection", "connection.router_pc")]
    [TestCase("extra_connection", "extra_connection", "topology.basic_home_network")]
    [TestCase("partial_connection", "partial_connection", "topology.basic_home_network")]
    public void ConnectionErrorConceptMap_RulesCoverValidationScheduleRows(
        string ruleId,
        string expectedErrorType,
        string expectedConceptId)
    {
        object rule = GetRule(ruleId);

        Assert.NotNull(rule, $"Rule '{ruleId}' was not found.");
        Assert.AreEqual(expectedErrorType, GetStringProperty(rule, "ErrorType"));
        Assert.AreEqual(expectedConceptId, GetStringProperty(rule, "RelatedConceptId"));
        Assert.AreEqual(expectedConceptId, InvokeGetConceptId(ruleId));
    }

    [Test]
    public void ConnectionErrorConceptMap_OnlyUsesAllowedConceptIds()
    {
        Type conceptMap = FindType("ConnectionErrorConceptMap");
        IEnumerable rules = (IEnumerable)conceptMap.GetField("Rules").GetValue(null);

        foreach (object rule in rules)
        {
            string relatedConceptId = GetStringProperty(rule, "RelatedConceptId");
            bool isAllowed = (bool)conceptMap
                .GetMethod("IsAllowedConceptId", BindingFlags.Public | BindingFlags.Static)
                .Invoke(null, new object[] { relatedConceptId });

            Assert.IsTrue(isAllowed, $"Rule '{GetStringProperty(rule, "RuleId")}' uses an unknown concept id.");
        }
    }

    private static string GetConstant(Type type, string name)
    {
        FieldInfo field = type.GetField(name, BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);
        Assert.NotNull(field, $"Constant '{name}' was not found on {type.FullName}.");
        return (string)field.GetRawConstantValue();
    }

    private static object GetRule(string ruleId)
    {
        Type conceptMap = FindType("ConnectionErrorConceptMap");
        IEnumerable rules = (IEnumerable)conceptMap.GetField("Rules").GetValue(null);

        foreach (object rule in rules)
        {
            if (GetStringProperty(rule, "RuleId") == ruleId)
            {
                return rule;
            }
        }

        return null;
    }

    private static string InvokeGetConceptId(string ruleId)
    {
        Type conceptMap = FindType("ConnectionErrorConceptMap");
        return (string)conceptMap
            .GetMethod("GetConceptId", BindingFlags.Public | BindingFlags.Static)
            .Invoke(null, new object[] { ruleId });
    }

    private static string GetStringProperty(object target, string name)
    {
        PropertyInfo property = target.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
        Assert.NotNull(property, $"Property '{name}' was not found on {target.GetType().FullName}.");
        return (string)property.GetValue(target);
    }

    private static Type FindType(string fullName)
    {
        Type type = AppDomain.CurrentDomain
            .GetAssemblies()
            .SelectMany(assembly => assembly.GetTypes())
            .FirstOrDefault(candidate => candidate.FullName == fullName || candidate.Name == fullName);

        Assert.NotNull(type, $"Type '{fullName}' was not found.");
        return type;
    }
}
