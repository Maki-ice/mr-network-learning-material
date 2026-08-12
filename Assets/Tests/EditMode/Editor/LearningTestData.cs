using System.Collections.Generic;
using TryAR.Learning;

/// <summary>
/// TryAR.Learning / TryAR.ProblemGeneration テスト共通のフィクスチャ。
/// 語彙は NetworkDefinitions.cs の実装値と同一（LearningVocabularyBridgeTests が
/// リフレクションで一致を検証している。ずれたらそちらが RED になる）。
/// </summary>
public static class LearningTestData
{
    public static readonly string[] AllowedConceptIds =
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
    };

    public static readonly string[] AllowedErrorTypes =
    {
        "wrong_cable_type",
        "wrong_router_port",
        "wrong_device_pair",
        "missing_connection",
        "extra_connection",
        "partial_connection"
    };

    /// <summary>検証を通る最小の概念マップ（3概念+前提2本）を作る。</summary>
    public static ConceptMapData CreateMinimalMap()
    {
        return new ConceptMapData
        {
            schemaVersion = "1.0",
            mapId = "home_network_test",
            displayName = "テスト用マップ",
            concepts = new List<ConceptNode>
            {
                CreateConcept("cable.optical_role", "cable", true, "wrong_cable_type"),
                CreateConcept("connection.sc_onu", "connection", true, "wrong_device_pair", "missing_connection"),
                CreateConcept("port.router_wan", "port", true, "wrong_router_port"),
                CreateConcept("topology.basic_home_network", "topology", true, "extra_connection")
            },
            prerequisites = new List<PrerequisiteEdge>
            {
                new PrerequisiteEdge { from = "cable.optical_role", to = "connection.sc_onu" },
                new PrerequisiteEdge { from = "connection.sc_onu", to = "topology.basic_home_network" }
            }
        };
    }

    public static ConceptNode CreateConcept(string conceptId, string category, bool observable, params string[] errorTypes)
    {
        return new ConceptNode
        {
            conceptId = conceptId,
            label = conceptId,
            description = "テスト用の説明",
            category = category,
            observable = observable,
            relatedErrorTypes = new List<string>(errorTypes)
        };
    }

    /// <summary>
    /// ExerciseLogger のセッション JSON と同じフィールド名を持つ最小フィクスチャ。
    /// 「誤接続2回（同一誤りの繰り返し）+ 完了」のシナリオ。
    /// </summary>
    public const string SessionJsonCompletedWithRepeatedError = @"{
        ""sessionId"": ""20260703_100000_P003"",
        ""participantId"": ""P003"",
        ""completionStatus"": ""completed"",
        ""hintRequestCount"": 0,
        ""totalDurationSeconds"": 300.0,
        ""eventRecords"": [
            { ""eventType"": ""SESSION_START"", ""connectionResult"": """", ""errorType"": """", ""relatedConceptId"": """" },
            { ""eventType"": ""CHECK"", ""connectionResult"": ""incorrect"", ""errorType"": ""wrong_cable_type"", ""relatedConceptId"": ""cable.optical_role"" },
            { ""eventType"": ""CHECK"", ""connectionResult"": ""incorrect"", ""errorType"": ""wrong_cable_type"", ""relatedConceptId"": ""cable.optical_role"" },
            { ""eventType"": ""CHECK"", ""connectionResult"": ""correct"", ""errorType"": """", ""relatedConceptId"": """" }
        ]
    }";

    /// <summary>「WAN/LAN の誤り2回 + 未完了」のシナリオ。</summary>
    public const string SessionJsonInterruptedWithRouterPortErrors = @"{
        ""sessionId"": ""20260703_110000_P003"",
        ""participantId"": ""P003"",
        ""completionStatus"": ""interrupted"",
        ""hintRequestCount"": 2,
        ""totalDurationSeconds"": 900.0,
        ""eventRecords"": [
            { ""eventType"": ""CHECK"", ""connectionResult"": ""incorrect"", ""errorType"": ""wrong_router_port"", ""relatedConceptId"": ""port.router_wan"" },
            { ""eventType"": ""CHECK"", ""connectionResult"": ""incorrect"", ""errorType"": ""wrong_router_port"", ""relatedConceptId"": ""port.router_wan"" }
        ]
    }";

    /// <summary>インメモリのセッション JSON 供給源（ISessionJsonSource のテスト用実装）。</summary>
    public class InMemorySessionJsonSource : ISessionJsonSource
    {
        private readonly List<SessionJsonEntry> _entries = new List<SessionJsonEntry>();

        public InMemorySessionJsonSource Add(string sourceName, string json)
        {
            _entries.Add(new SessionJsonEntry { SourceName = sourceName, Json = json });
            return this;
        }

        public IEnumerable<SessionJsonEntry> EnumerateSessionJson()
        {
            return _entries;
        }
    }
}
