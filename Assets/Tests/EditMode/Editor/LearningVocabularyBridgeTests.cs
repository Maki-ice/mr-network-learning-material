using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TryAR.Learning;

/// <summary>
/// TryAR.Learning（asmdef 分離のため Assembly-CSharp を参照できない）と既存実装の整合を
/// リフレクションで検証するブリッジテスト。
/// これが RED になったら NetworkDefinitions.cs / ExerciseLogger.cs と Learning 側の契約が
/// ずれている（どちらを直すかはユーザー判断。独断でどちらかに合わせない）。
/// </summary>
public class LearningVocabularyBridgeTests
{
    [Test]
    public void AllowedConceptIds_MatchNetworkDefinitions()
    {
        Type conceptMap = FindType("ConnectionErrorConceptMap");
        var implemented = (string[])conceptMap.GetField("AllowedConceptIds").GetValue(null);

        CollectionAssert.AreEquivalent(LearningTestData.AllowedConceptIds, implemented);
    }

    [Test]
    public void AllowedErrorTypes_MatchNetworkDefinitions()
    {
        Type errorTypes = FindType("ConnectionErrorTypes");
        string[] implemented = errorTypes
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral)
            .Select(field => (string)field.GetRawConstantValue())
            .ToArray();

        CollectionAssert.AreEquivalent(LearningTestData.AllowedErrorTypes, implemented);
    }

    [Test]
    public void CompletionAwardConcepts_AreAllInAllowedVocabulary()
    {
        foreach (string conceptId in ConceptMasteryEstimator.CompletionAwardConceptIds)
        {
            CollectionAssert.Contains(LearningTestData.AllowedConceptIds, conceptId);
        }
    }

    [Test]
    public void SessionLogData_FieldsExistOnExerciseLoggerSession()
    {
        // SessionLogData は ExerciseLogger.ExerciseSession の JSON 出力を読む契約（ADR-1/ADR-7）。
        // 読み取りに使うフィールド名と型が実装側に存在することを検証する。
        Type sessionType = FindType("TryAR.ExerciseManage.ExerciseLogger+ExerciseSession");

        AssertFieldType(sessionType, "sessionId", typeof(string));
        AssertFieldType(sessionType, "participantId", typeof(string));
        AssertFieldType(sessionType, "completionStatus", typeof(string));
        AssertFieldType(sessionType, "hintRequestCount", typeof(int));
        AssertFieldType(sessionType, "totalDurationSeconds", typeof(float));

        FieldInfo eventRecords = sessionType.GetField("eventRecords");
        Assert.NotNull(eventRecords, "eventRecords フィールドが存在すること");
    }

    [Test]
    public void SessionEventRecord_FieldsExistOnExerciseLoggerEvent()
    {
        Type eventType = FindType("TryAR.ExerciseManage.ExerciseLogger+ExerciseEvent");

        AssertFieldType(eventType, "eventType", typeof(string));
        AssertFieldType(eventType, "connectionResult", typeof(string));
        AssertFieldType(eventType, "errorType", typeof(string));
        AssertFieldType(eventType, "relatedConceptId", typeof(string));
    }

    private static void AssertFieldType(Type declaringType, string fieldName, Type expectedType)
    {
        FieldInfo field = declaringType.GetField(fieldName);
        Assert.NotNull(field, $"{declaringType.Name}.{fieldName} が存在すること");
        Assert.AreEqual(expectedType, field.FieldType, $"{declaringType.Name}.{fieldName} の型");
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
}
