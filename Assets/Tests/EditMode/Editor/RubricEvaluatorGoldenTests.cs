using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// RubricEvaluator の評価ロジックと AI プロンプト向け文言のゴールデンテスト。
/// グレード閾値・スキャフォールディング指示文は AI ヒントの調子を決める急所。
/// RED になったら変更が意図したものか確認し、意図的なら期待値を更新する（理由をコミットに書く）。
/// </summary>
public class RubricEvaluatorGoldenTests
{
    private GameObject _evaluatorObject;
    private object _evaluator;
    private Type _evaluatorType;
    private Type _sessionType;

    [SetUp]
    public void SetUp()
    {
        _evaluatorType = FindType("TryAR.ExerciseManage.RubricEvaluator");
        _sessionType = FindType("TryAR.ExerciseManage.ExerciseLogger+ExerciseSession");
        _evaluatorObject = new GameObject("RubricEvaluatorUnderTest");
        _evaluator = _evaluatorObject.AddComponent(_evaluatorType);

        // 他テストの影響を受けないよう ExerciseLogger シングルトンを明示的に空にする
        Type loggerType = FindType("TryAR.ExerciseManage.ExerciseLogger");
        loggerType.GetProperty("Instance").SetMethod.Invoke(null, new object[] { null });
    }

    [TearDown]
    public void TearDown()
    {
        if (_evaluatorObject != null)
        {
            UnityEngine.Object.DestroyImmediate(_evaluatorObject);
        }
    }

    // グレード閾値（Inspector 既定値）: A: 0err/<5min/0hint, B: ≤2/<7/≤2, C: ≤5/<10/≤5, D: それ以外
    [TestCase(0, 240f, 0, "A")]
    [TestCase(0, 299f, 0, "A")]
    [TestCase(1, 240f, 0, "B")]
    [TestCase(2, 360f, 2, "B")]
    [TestCase(3, 240f, 0, "C")]
    [TestCase(5, 540f, 5, "C")]
    [TestCase(6, 60f, 0, "D")]
    [TestCase(0, 600f, 0, "D")]
    [TestCase(0, 60f, 6, "D")]
    public void CalculateGrade_DefaultThresholds_MatchGolden(
        int errorCount, float durationSeconds, int hintCount, string expectedGrade)
    {
        object session = CreateSession(errorCount, durationSeconds, hintCount);

        object grade = InvokePrivate("CalculateGrade", new[] { session });

        Assert.AreEqual(expectedGrade, grade.ToString());
    }

    // スキャフォールディング閾値（既定値）: ≤2 → Minimal, 3〜4 → Moderate, ≥5 → Direct
    [TestCase(0, "Minimal")]
    [TestCase(2, "Minimal")]
    [TestCase(3, "Moderate")]
    [TestCase(4, "Moderate")]
    [TestCase(5, "Direct")]
    [TestCase(10, "Direct")]
    public void CalculateScaffoldingLevel_DefaultThresholds_MatchGolden(int errorCount, string expectedLevel)
    {
        object level = InvokePrivate("CalculateScaffoldingLevel", new object[] { errorCount });

        Assert.AreEqual(expectedLevel, level.ToString());
    }

    [Test]
    public void AnalyzeStruggles_RepeatedConnectAttempts_ProducesGoldenDescription()
    {
        object session = CreateSession(0, 60f, 0);
        IList events = (IList)_sessionType.GetField("connectionEvents").GetValue(session);
        events.Add(CreateConnectionEvent("CONNECT", "PC", "Router"));
        events.Add(CreateConnectionEvent("CONNECT", "Router", "PC"));   // 逆順でも同一ペアに正規化される
        events.Add(CreateConnectionEvent("DISCONNECT", "PC", "Router")); // CONNECT 以外は数えない
        events.Add(CreateConnectionEvent("CONNECT", "ONU", "SC"));       // 1回のみ → 苦労と見なさない

        IList struggles = (IList)InvokePrivate("AnalyzeStruggles", new[] { session });

        Assert.AreEqual(1, struggles.Count);
        object struggle = struggles[0];
        Assert.AreEqual("PC-Router", GetStructField<string>(struggle, "DevicePair"));
        Assert.AreEqual(2, GetStructField<int>(struggle, "FailureCount"));
        Assert.AreEqual("PCとRouterの接続に2回試行しました", GetStructField<string>(struggle, "Description"));
    }

    [Test]
    public void GetGradeDescription_AllGrades_MatchGolden()
    {
        var expected = new Dictionary<string, string>
        {
            { "A", "A（優秀）: 素晴らしい成績です！" },
            { "B", "B（良好）: 良い成績です。" },
            { "C", "C（普通）: もう少し練習すればさらに上達できます。" },
            { "D", "D（要改善）: 基礎から復習することをお勧めします。" }
        };
        FieldInfo gradeField = _evaluatorType.GetField("_currentGrade", BindingFlags.NonPublic | BindingFlags.Instance);
        Type gradeEnum = FindType("TryAR.ExerciseManage.RubricEvaluator+PerformanceGrade");
        MethodInfo method = _evaluatorType.GetMethod("GetGradeDescription");

        foreach (KeyValuePair<string, string> pair in expected)
        {
            gradeField.SetValue(_evaluator, Enum.Parse(gradeEnum, pair.Key));
            Assert.AreEqual(pair.Value, (string)method.Invoke(_evaluator, null), $"Grade {pair.Key}");
        }
    }

    [Test]
    public void GetStruggleSummary_NoStruggles_MatchesGolden()
    {
        string summary = (string)_evaluatorType.GetMethod("GetStruggleSummary").Invoke(_evaluator, null);

        Assert.AreEqual("特に目立った苦労は見られませんでした。", summary);
    }

    [Test]
    public void GetScaffoldingInstruction_WithoutSession_ReturnsModerateGoldenText()
    {
        // ExerciseLogger.Instance が無い場合は標準モードにフォールバックする仕様
        string instruction = (string)_evaluatorType.GetMethod("GetScaffoldingInstruction").Invoke(_evaluator, null);

        string expected =
            "\n" +
            "## スキャフォールディング指示（標準モード）\n" +
            "バランスの取れたヒントを提供してください。\n" +
            "- ある程度の方向性を示しつつ、考える余地を残してください\n" +
            "- 必要に応じて具体的なアドバイスも含めてください";

        Assert.AreEqual(expected, Normalize(instruction));
    }

    #region Helpers

    private static string Normalize(string text)
    {
        return text.Replace("\r\n", "\n");
    }

    private object CreateSession(int errorCount, float durationSeconds, int hintCount)
    {
        object session = Activator.CreateInstance(_sessionType);
        _sessionType.GetField("errorCount").SetValue(session, errorCount);
        _sessionType.GetField("totalDurationSeconds").SetValue(session, durationSeconds);
        _sessionType.GetField("hintRequestCount").SetValue(session, hintCount);
        return session;
    }

    private static object CreateConnectionEvent(string eventType, string deviceA, string deviceB)
    {
        Type type = FindType("TryAR.ExerciseManage.ExerciseLogger+ConnectionEvent");
        object evt = Activator.CreateInstance(type);
        type.GetField("eventType").SetValue(evt, eventType);
        type.GetField("deviceA").SetValue(evt, deviceA);
        type.GetField("deviceB").SetValue(evt, deviceB);
        return evt;
    }

    private object InvokePrivate(string methodName, object[] args)
    {
        MethodInfo method = _evaluatorType.GetMethod(methodName, BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.NotNull(method, $"{methodName} が存在すること");
        return method.Invoke(_evaluator, args);
    }

    private static T GetStructField<T>(object instance, string fieldName)
    {
        FieldInfo field = instance.GetType().GetField(fieldName);
        Assert.NotNull(field, $"{fieldName} が存在すること");
        return (T)field.GetValue(instance);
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
