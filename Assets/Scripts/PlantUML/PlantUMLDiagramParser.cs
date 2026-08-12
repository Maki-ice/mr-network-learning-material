using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace TryAR.PlantUML
{
    public sealed class ParsedPlantUMLDiagram
    {
        public readonly List<ParsedPlantUMLNode> Nodes = new List<ParsedPlantUMLNode>();
        public readonly List<ParsedPlantUMLConnection> Connections = new List<ParsedPlantUMLConnection>();
        public bool HasNoConnectionsNote { get; set; }
    }

    public sealed class ParsedPlantUMLNode
    {
        public ParsedPlantUMLNode(string alias, string label)
        {
            Alias = alias;
            Label = label;
        }

        public string Alias { get; }
        public string Label { get; }
        public string Ports { get; set; }
    }

    public sealed class ParsedPlantUMLConnection
    {
        public ParsedPlantUMLConnection(string sourceAlias, string targetAlias, string label, bool isPartial)
        {
            SourceAlias = sourceAlias;
            TargetAlias = targetAlias;
            Label = label;
            IsPartial = isPartial;
        }

        public string SourceAlias { get; }
        public string TargetAlias { get; }
        public string Label { get; }
        public bool IsPartial { get; }
    }

    public static class PlantUMLDiagramParser
    {
        private static readonly Regex NodeRegex = new Regex(
            @"^\s*(?:rectangle|object)\s+""(?<label>[^""]+)""\s+as\s+(?<alias>[A-Za-z0-9_]+)",
            RegexOptions.Compiled);

        private static readonly Regex ConnectionRegex = new Regex(
            @"^\s*(?<source>[A-Za-z0-9_]+)\s*(?<line>--|\.\.)\s*(?<target>[A-Za-z0-9_]+)(?:\s*:\s*(?<label>.+))?\s*$",
            RegexOptions.Compiled);

        public static ParsedPlantUMLDiagram Parse(string plantUmlCode)
        {
            var diagram = new ParsedPlantUMLDiagram();
            var aliases = new HashSet<string>();
            ParsedPlantUMLNode currentNodeBlock = null;

            if (string.IsNullOrWhiteSpace(plantUmlCode))
            {
                return diagram;
            }

            string[] lines = plantUmlCode.Replace("\r\n", "\n").Split('\n');
            foreach (string rawLine in lines)
            {
                string line = rawLine.Trim();
                if (line == "}")
                {
                    currentNodeBlock = null;
                    continue;
                }

                if (line.Length == 0 || IsPlantUmlDirective(line))
                {
                    continue;
                }

                if (currentNodeBlock != null)
                {
                    const string portsPrefix = "Ports =";
                    if (line.StartsWith(portsPrefix))
                    {
                        currentNodeBlock.Ports = line.Substring(portsPrefix.Length).Trim();
                    }
                    continue;
                }

                if (line.Contains("No connections"))
                {
                    diagram.HasNoConnectionsNote = true;
                }

                Match nodeMatch = NodeRegex.Match(line);
                if (nodeMatch.Success)
                {
                    string alias = nodeMatch.Groups["alias"].Value;
                    if (aliases.Add(alias))
                    {
                        var node = new ParsedPlantUMLNode(alias, nodeMatch.Groups["label"].Value);
                        diagram.Nodes.Add(node);
                        if (line.EndsWith("{"))
                        {
                            currentNodeBlock = node;
                        }
                    }
                    continue;
                }

                Match connectionMatch = ConnectionRegex.Match(line);
                if (connectionMatch.Success)
                {
                    diagram.Connections.Add(new ParsedPlantUMLConnection(
                        connectionMatch.Groups["source"].Value,
                        connectionMatch.Groups["target"].Value,
                        connectionMatch.Groups["label"].Value.Trim(),
                        connectionMatch.Groups["line"].Value == ".."));
                }
            }

            return diagram;
        }

        private static bool IsPlantUmlDirective(string line)
        {
            return line.StartsWith("@") ||
                   line.StartsWith("scale ") ||
                   line.StartsWith("left to right") ||
                   line.StartsWith("skinparam ") ||
                   line.StartsWith("note ") ||
                   line == "end note";
        }
    }
}
