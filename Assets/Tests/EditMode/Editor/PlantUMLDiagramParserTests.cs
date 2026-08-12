using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

public class PlantUMLDiagramParserTests
{
    private Type parserType;

    [SetUp]
    public void SetUp()
    {
        parserType = FindType("TryAR.PlantUML.PlantUMLDiagramParser");
    }

    [Test]
    public void Parse_ReturnsEmptyDiagram_WhenInputIsNullOrWhitespace()
    {
        object nullResult = Parse(null);
        object whitespaceResult = Parse("   \r\n\t");

        Assert.AreEqual(0, CountCollection(GetMember(nullResult, "Nodes")));
        Assert.AreEqual(0, CountCollection(GetMember(nullResult, "Connections")));
        Assert.IsFalse((bool)GetMember(nullResult, "HasNoConnectionsNote"));

        Assert.AreEqual(0, CountCollection(GetMember(whitespaceResult, "Nodes")));
        Assert.AreEqual(0, CountCollection(GetMember(whitespaceResult, "Connections")));
        Assert.IsFalse((bool)GetMember(whitespaceResult, "HasNoConnectionsNote"));
    }

    [Test]
    public void Parse_ReadsRectangleAndObjectNodes()
    {
        object diagram = Parse(
            "@startuml\n" +
            "rectangle \"Router\" as R1\n" +
            "object \"PC\" as PC1\n" +
            "@enduml");

        object nodes = GetMember(diagram, "Nodes");

        Assert.AreEqual(2, CountCollection(nodes));
        AssertNode(GetItem(nodes, 0), "R1", "Router");
        AssertNode(GetItem(nodes, 1), "PC1", "PC");
    }

    [Test]
    public void Parse_ReadsSolidConnectionWithLabel()
    {
        object diagram = Parse(
            "@startuml\n" +
            "rectangle \"Router\" as R1\n" +
            "rectangle \"PC\" as PC1\n" +
            "R1 -- PC1 : LAN\n" +
            "@enduml");

        object connections = GetMember(diagram, "Connections");

        Assert.AreEqual(1, CountCollection(connections));
        AssertConnection(GetItem(connections, 0), "R1", "PC1", "LAN", false);
    }

    [Test]
    public void Parse_ReadsPartialConnection()
    {
        object diagram = Parse(
            "@startuml\n" +
            "R1 .. UnconnectedEnd : open\n" +
            "@enduml");

        object connections = GetMember(diagram, "Connections");

        Assert.AreEqual(1, CountCollection(connections));
        AssertConnection(GetItem(connections, 0), "R1", "UnconnectedEnd", "open", true);
    }

    [Test]
    public void Parse_ReadsNodePortsFromBlock()
    {
        object diagram = Parse(
            "@startuml\n" +
            "object \"Router\" as R1 {\n" +
            "  Type = Router\n" +
            "  Ports = WAN, LAN1\n" +
            "}\n" +
            "@enduml");

        object node = GetItem(GetMember(diagram, "Nodes"), 0);

        Assert.AreEqual("WAN, LAN1", GetMember(node, "Ports"));
    }

    [Test]
    public void Parse_DoesNotDuplicateNodesWithSameAlias()
    {
        object diagram = Parse(
            "@startuml\n" +
            "rectangle \"Router\" as R1\n" +
            "rectangle \"Duplicate Router\" as R1\n" +
            "@enduml");

        object nodes = GetMember(diagram, "Nodes");

        Assert.AreEqual(1, CountCollection(nodes));
        AssertNode(GetItem(nodes, 0), "R1", "Router");
    }

    [Test]
    public void Parse_DetectsNoConnectionsNote()
    {
        object diagram = Parse(
            "@startuml\n" +
            "note as N1\n" +
            "  No connections\n" +
            "end note\n" +
            "@enduml");

        Assert.IsTrue((bool)GetMember(diagram, "HasNoConnectionsNote"));
    }

    [Test]
    public void Parse_TrimsConnectionLabel()
    {
        object diagram = Parse(
            "@startuml\n" +
            "R1 -- PC1 :   LAN Cable   \n" +
            "@enduml");

        object connection = GetItem(GetMember(diagram, "Connections"), 0);

        Assert.AreEqual("LAN Cable", GetMember(connection, "Label"));
    }

    private object Parse(string plantUmlCode)
    {
        MethodInfo parse = parserType.GetMethod("Parse", BindingFlags.Public | BindingFlags.Static);
        Assert.NotNull(parse, "PlantUMLDiagramParser.Parse was not found.");
        return parse.Invoke(null, new object[] { plantUmlCode });
    }

    private static void AssertNode(object node, string expectedAlias, string expectedLabel)
    {
        Assert.AreEqual(expectedAlias, GetMember(node, "Alias"));
        Assert.AreEqual(expectedLabel, GetMember(node, "Label"));
    }

    private static void AssertConnection(
        object connection,
        string expectedSourceAlias,
        string expectedTargetAlias,
        string expectedLabel,
        bool expectedIsPartial)
    {
        Assert.AreEqual(expectedSourceAlias, GetMember(connection, "SourceAlias"));
        Assert.AreEqual(expectedTargetAlias, GetMember(connection, "TargetAlias"));
        Assert.AreEqual(expectedLabel, GetMember(connection, "Label"));
        Assert.AreEqual(expectedIsPartial, GetMember(connection, "IsPartial"));
    }

    private static object GetMember(object target, string name)
    {
        PropertyInfo property = target.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public);
        if (property != null)
        {
            return property.GetValue(target);
        }

        FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public);
        Assert.NotNull(field, $"Member '{name}' was not found on {target.GetType().FullName}.");
        return field.GetValue(target);
    }

    private static int CountCollection(object collection)
    {
        PropertyInfo count = collection.GetType().GetProperty("Count", BindingFlags.Instance | BindingFlags.Public);
        Assert.NotNull(count, $"Count property was not found on {collection.GetType().FullName}.");
        return (int)count.GetValue(collection);
    }

    private static object GetItem(object collection, int index)
    {
        PropertyInfo indexer = collection.GetType().GetProperty("Item", BindingFlags.Instance | BindingFlags.Public);
        Assert.NotNull(indexer, $"Indexer was not found on {collection.GetType().FullName}.");
        return indexer.GetValue(collection, new object[] { index });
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
}
