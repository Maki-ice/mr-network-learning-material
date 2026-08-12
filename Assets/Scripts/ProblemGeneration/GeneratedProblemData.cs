using System;
using System.Collections.Generic;

namespace TryAR.ProblemGeneration
{
    /// <summary>
    /// AI 生成問題（docs/specifications/GENERATED_PROBLEM_SCHEMA.md v1.0）のメモリ表現。
    /// フィールド名はスキーマの camelCase に一致させている。
    /// GeneratedProblemValidator（D5）の検証を通過したものだけが ScenarioData に変換される。
    /// </summary>
    [Serializable]
    public class GeneratedProblemData
    {
        public string schemaVersion;
        public string problemId;
        public string generatedAt;
        public string learnerId;
        public List<string> targetConcepts = new List<string>();
        public List<string> maintainConcepts = new List<string>();
        public int difficulty;
        public string problemText;
        public string learningGoal;
        public GeneratedScenario scenario;
        public string plantUml;
    }

    /// <summary>生成問題の演習定義本体（GENERATED_PROBLEM_SCHEMA §3。ScenarioData 構造化定義と 1:1）。</summary>
    [Serializable]
    public class GeneratedScenario
    {
        public List<GeneratedDevice> devices = new List<GeneratedDevice>();
        public List<GeneratedConnection> connections = new List<GeneratedConnection>();
        public List<GeneratedConstraint> constraints = new List<GeneratedConstraint>();
    }

    /// <summary>生成問題の機器定義（→ ScenarioDeviceData）。</summary>
    [Serializable]
    public class GeneratedDevice
    {
        public string deviceId;
        public string displayName;
        public string deviceType;
    }

    /// <summary>生成問題の接続定義（→ ScenarioConnectionDefinition）。</summary>
    [Serializable]
    public class GeneratedConnection
    {
        public string deviceAId;
        public string portAId;
        public string deviceBId;
        public string portBId;
        public string cableType;
    }

    /// <summary>生成問題の制約定義（→ ScenarioConstraintData）。</summary>
    [Serializable]
    public class GeneratedConstraint
    {
        public string constraintId;
        public string constraintType;
        public string description;
    }
}
