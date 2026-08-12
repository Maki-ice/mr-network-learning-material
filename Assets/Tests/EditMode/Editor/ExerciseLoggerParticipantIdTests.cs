using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class ExerciseLoggerParticipantIdTests
{
    private GameObject loggerObject;
    private Component logger;
    private Type loggerType;
    private string testLogFolder;

    [SetUp]
    public void SetUp()
    {
        loggerType = FindType("TryAR.ExerciseManage.ExerciseLogger");
        ClearSingleton();

        testLogFolder = "ExerciseLoggerParticipantIdTests_" + Guid.NewGuid().ToString("N");
        loggerObject = new GameObject("ExerciseLogger");
        logger = loggerObject.AddComponent(loggerType);

        SetPrivateField(logger, "_logFolderName", testLogFolder);
        SetPrivateField(logger, "_participantCounter", 0);
    }

    [TearDown]
    public void TearDown()
    {
        if (loggerObject != null)
        {
            UnityEngine.Object.DestroyImmediate(loggerObject);
        }

        ClearSingleton();

        string logDirectory = Path.Combine(Application.persistentDataPath, testLogFolder);
        if (Directory.Exists(logDirectory))
        {
            Directory.Delete(logDirectory, true);
        }
    }

    [Test]
    public void SetParticipantIdBeforeSession_UsesExplicitIdForNextSession()
    {
        Assert.IsTrue(InvokeBool("SetParticipantId", " P042 "));
        Assert.AreEqual("P042", GetStringProperty("NextParticipantId"));

        InvokeVoid("StartSession");

        Assert.AreEqual("P042", GetCurrentSessionField<string>("participantId"));
        Assert.AreEqual("P043", GetStringProperty("NextParticipantId"));
    }

    [Test]
    public void SetParticipantIdDuringActiveSession_UpdatesCurrentSessionAndExistingEventRows()
    {
        InvokeVoid("StartSession");
        Assert.AreEqual("P001", GetCurrentSessionField<string>("participantId"));
        Assert.That(GetEventRecordParticipantIds(), Is.Not.Empty);

        Assert.IsTrue(InvokeBool("SetParticipantId", " P099 "));
        InvokeVoid("LogCheckAttempt", false, 0, 3, "wrong_cable_type", "cable.lan_role");

        Assert.AreEqual("P099", GetCurrentSessionField<string>("participantId"));
        Assert.IsTrue(GetEventRecordParticipantIds().All(participantId => participantId == "P099"));
        Assert.AreEqual("P100", GetStringProperty("NextParticipantId"));
    }

    [Test]
    public void SetNextParticipantIdDuringActiveSession_IsRejected()
    {
        InvokeVoid("StartSession");

        Assert.IsFalse(InvokeBool("SetNextParticipantId", "P050"));

        Assert.AreEqual("P001", GetCurrentSessionField<string>("participantId"));
        Assert.AreEqual("P002", GetStringProperty("NextParticipantId"));
    }

    private void InvokeVoid(string methodName, params object[] args)
    {
        MethodInfo method = FindPublicMethod(methodName, args);
        method.Invoke(logger, args);
    }

    private bool InvokeBool(string methodName, params object[] args)
    {
        MethodInfo method = FindPublicMethod(methodName, args);
        return (bool)method.Invoke(logger, args);
    }

    private MethodInfo FindPublicMethod(string methodName, object[] args)
    {
        MethodInfo method = loggerType
            .GetMethods(BindingFlags.Instance | BindingFlags.Public)
            .FirstOrDefault(candidate =>
            {
                if (candidate.Name != methodName)
                {
                    return false;
                }

                ParameterInfo[] parameters = candidate.GetParameters();
                if (parameters.Length != args.Length)
                {
                    return false;
                }

                for (int i = 0; i < parameters.Length; i++)
                {
                    if (args[i] == null)
                    {
                        continue;
                    }

                    if (!parameters[i].ParameterType.IsAssignableFrom(args[i].GetType()))
                    {
                        return false;
                    }
                }

                return true;
            });

        Assert.NotNull(method, $"Method '{methodName}' with {args.Length} argument(s) was not found.");
        return method;
    }

    private string GetStringProperty(string propertyName)
    {
        PropertyInfo property = loggerType.GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public);
        Assert.NotNull(property, $"Property '{propertyName}' was not found.");
        return (string)property.GetValue(logger);
    }

    private T GetCurrentSessionField<T>(string fieldName)
    {
        object currentSession = GetCurrentSession();
        FieldInfo field = currentSession.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Public);
        Assert.NotNull(field, $"Session field '{fieldName}' was not found.");
        return (T)field.GetValue(currentSession);
    }

    private string[] GetEventRecordParticipantIds()
    {
        object currentSession = GetCurrentSession();
        FieldInfo eventRecordsField = currentSession.GetType().GetField("eventRecords", BindingFlags.Instance | BindingFlags.Public);
        Assert.NotNull(eventRecordsField, "Session field 'eventRecords' was not found.");

        IEnumerable eventRecords = (IEnumerable)eventRecordsField.GetValue(currentSession);
        return eventRecords
            .Cast<object>()
            .Select(record => (string)record.GetType().GetField("participantId").GetValue(record))
            .ToArray();
    }

    private object GetCurrentSession()
    {
        PropertyInfo property = loggerType.GetProperty("CurrentSession", BindingFlags.Instance | BindingFlags.Public);
        Assert.NotNull(property, "Property 'CurrentSession' was not found.");
        object currentSession = property.GetValue(logger);
        Assert.NotNull(currentSession, "CurrentSession was null.");
        return currentSession;
    }

    private void SetPrivateField(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(field, $"Field '{fieldName}' was not found.");
        field.SetValue(target, value);
    }

    private void ClearSingleton()
    {
        FieldInfo instanceField = loggerType.GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);

        Assert.NotNull(instanceField, "ExerciseLogger.Instance backing field was not found.");
        instanceField.SetValue(null, null);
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
