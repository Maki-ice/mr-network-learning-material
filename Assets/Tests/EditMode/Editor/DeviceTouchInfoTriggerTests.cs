#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class DeviceTouchInfoTriggerTests
{
    private readonly List<GameObject> _objectsToDestroy = new List<GameObject>();
    private TypeCache _types;

    [SetUp]
    public void SetUp()
    {
        _types = new TypeCache();
    }

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in _objectsToDestroy)
        {
            if (go != null)
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        _objectsToDestroy.Clear();
    }

    [Test]
    public void HandleTouchSelectsTargetForHandLayer()
    {
        TestContextData context = CreateContext("TargetA", "Router");
        Collider hand = CreateCollider("Hand", 8);

        InvokeHandleTouch(context, hand);

        Assert.That(GetCurrentSelectedTarget(context.Manager), Is.SameAs(context.Target));
    }

    [Test]
    public void HandleTouchIgnoresNonHandLayer()
    {
        TestContextData context = CreateContext("TargetA", "Router");
        Collider other = CreateCollider("Other", 0);

        InvokeHandleTouch(context, other);

        Assert.That(GetCurrentSelectedTarget(context.Manager), Is.Null);
    }

    [Test]
    public void HandleTouchKeepsSelectionWhenSameTargetTouchesAgain()
    {
        TestContextData context = CreateContext("TargetA", "Router");
        Collider hand = CreateCollider("Hand", 8);

        InvokeHandleTouch(context, hand);
        InvokeHandleTouch(context, hand);

        Assert.That(GetCurrentSelectedTarget(context.Manager), Is.SameAs(context.Target));
    }

    [Test]
    public void HandleTouchSwitchesSelectionToDifferentTarget()
    {
        Component manager = CreateManager();
        TestContextData first = CreateContext("TargetA", "Router", manager);
        TestContextData second = CreateContext("TargetB", "ONU", manager);
        Collider hand = CreateCollider("Hand", 8);

        InvokeHandleTouch(first, hand);
        InvokeHandleTouch(second, hand);

        Assert.That(GetCurrentSelectedTarget(manager), Is.SameAs(second.Target));
    }

    private TestContextData CreateContext(string targetName, string deviceType, Component manager = null)
    {
        manager ??= CreateManager();

        GameObject targetObject = CreateGameObject($"DeviceTouchInfoTriggerTests_{targetName}");
        Component target = targetObject.AddComponent(_types.NetworkDeviceIdentityType);
        _types.NetworkDeviceIdentityType.GetField("deviceName").SetValue(target, targetName);
        _types.NetworkDeviceIdentityType.GetField("deviceType").SetValue(
            target,
            Enum.Parse(_types.DeviceTypeType, deviceType));
        targetObject.AddComponent<BoxCollider>();

        Component trigger = targetObject.AddComponent(_types.TriggerType);
        SetPrivateField(_types.TriggerType, trigger, "_targetDevice", target);
        SetPrivateField(_types.TriggerType, trigger, "_learningManager", manager);

        return new TestContextData(_types.TriggerType, trigger, target, manager);
    }

    private Component CreateManager()
    {
        GameObject managerObject = CreateGameObject("DeviceTouchInfoTriggerTests_Manager");
        return managerObject.AddComponent(_types.DeviceLearningManagerType);
    }

    private Collider CreateCollider(string name, int layer)
    {
        GameObject colliderObject = CreateGameObject($"DeviceTouchInfoTriggerTests_{name}");
        colliderObject.layer = layer;
        return colliderObject.AddComponent<BoxCollider>();
    }

    private GameObject CreateGameObject(string name)
    {
        GameObject go = new GameObject(name);
        _objectsToDestroy.Add(go);
        return go;
    }

    private static object GetCurrentSelectedTarget(Component manager)
    {
        return manager.GetType().GetProperty("CurrentSelectedTarget").GetValue(manager);
    }

    private static void InvokeHandleTouch(TestContextData context, Collider other)
    {
        MethodInfo method = context.TriggerType.GetMethod("HandleTouch", BindingFlags.Instance | BindingFlags.Public);
        Assert.That(method, Is.Not.Null);
        method.Invoke(context.Trigger, new object[] { other });
    }

    private static void SetPrivateField(Type type, object instance, string fieldName, object value)
    {
        FieldInfo field = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"Field '{fieldName}' was not found.");
        field.SetValue(instance, value);
    }

    private sealed class TypeCache
    {
        public TypeCache()
        {
            TriggerType = FindType("TryAR.UI.DeviceTouchInfoTrigger");
            Assert.That(TriggerType, Is.Not.Null, "DeviceTouchInfoTrigger must exist before these tests can pass.");

            DeviceLearningManagerType = FindRequiredType("TryAR.ExerciseManage.DeviceLearningManager");
            NetworkDeviceIdentityType = FindRequiredType("NetworkDeviceIdentity");
            DeviceTypeType = FindRequiredType("DeviceType");
        }

        public Type TriggerType { get; }
        public Type DeviceLearningManagerType { get; }
        public Type NetworkDeviceIdentityType { get; }
        public Type DeviceTypeType { get; }

        private static Type FindRequiredType(string fullName)
        {
            Type type = FindType(fullName);
            Assert.That(type, Is.Not.Null, $"Type '{fullName}' was not found.");
            return type;
        }

        private static Type FindType(string fullName)
        {
            Type[] types = AppDomain.CurrentDomain
                .GetAssemblies()
                .SelectMany(assembly => assembly.GetTypes())
                .ToArray();

            return types.FirstOrDefault(candidate => candidate.FullName == fullName)
                ?? types.FirstOrDefault(candidate => candidate.Name == fullName);
        }
    }

    private sealed class TestContextData
    {
        public TestContextData(Type triggerType, Component trigger, Component target, Component manager)
        {
            TriggerType = triggerType;
            Trigger = trigger;
            Target = target;
            Manager = manager;
        }

        public Type TriggerType { get; }
        public Component Trigger { get; }
        public Component Target { get; }
        public Component Manager { get; }
    }
}
#endif
