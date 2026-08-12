#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class SnapZoneManagerTests
{
    private TypeCache typeCache;

    [SetUp]
    public void SetUp()
    {
        typeCache = new TypeCache();
    }

    [TearDown]
    public void TearDown()
    {
        GameObject[] objectsToDestroy = UnityEngine.Object
            .FindObjectsByType<GameObject>(FindObjectsSortMode.None)
            .Where(go => go != null && go.name.StartsWith("SnapZoneManagerTests_"))
            .ToArray();

        foreach (GameObject go in objectsToDestroy)
        {
            if (go != null)
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        FieldInfo instanceField = typeCache.SnapZoneManagerType.GetField(
            "<Instance>k__BackingField",
            BindingFlags.Static | BindingFlags.NonPublic);
        instanceField?.SetValue(null, null);
    }

    [Test]
    public void FindNearestValidZoneUsesRadiusWhenTriggerDidNotEnter()
    {
        Component manager = CreateManager(0.05f);
        Component zone = CreateZone("SnapZoneManagerTests_Zone", "LAN", Vector3.zero);
        Component plug = CreatePlug("SnapZoneManagerTests_LANPlug", "LAN", new Vector3(0.03f, 0f, 0f));

        typeCache.SnapZoneManagerType.GetMethod("RegisterSnapZone").Invoke(manager, new object[] { zone });

        object found = InvokeFindNearestValidZone(manager, plug);

        Assert.That(found, Is.SameAs(zone));
    }

    [Test]
    public void FindNearestValidZoneRejectsObjectsOutsideRadius()
    {
        Component manager = CreateManager(0.05f);
        Component zone = CreateZone("SnapZoneManagerTests_FarZone", "LAN", Vector3.zero);
        Component plug = CreatePlug("SnapZoneManagerTests_FarLANPlug", "LAN", new Vector3(0.08f, 0f, 0f));

        typeCache.SnapZoneManagerType.GetMethod("RegisterSnapZone").Invoke(manager, new object[] { zone });

        object found = InvokeFindNearestValidZone(manager, plug);

        Assert.That(found, Is.Null);
    }

    private Component CreateManager(float maxSnapRadius)
    {
        GameObject go = new GameObject("SnapZoneManagerTests_Manager");
        Component manager = go.AddComponent(typeCache.SnapZoneManagerType);
        typeCache.SnapZoneManagerType.GetField("maxSnapRadius").SetValue(manager, maxSnapRadius);
        return manager;
    }

    private Component CreateZone(string name, string allowedTypeName, Vector3 targetPosition)
    {
        GameObject zoneObject = new GameObject(name);
        Component zone = zoneObject.AddComponent(typeCache.SimpleSnapZoneType);

        GameObject target = new GameObject("SnapZoneManagerTests_Target");
        target.transform.SetParent(zoneObject.transform, false);
        target.transform.position = targetPosition;

        object config = Activator.CreateInstance(typeCache.SnapConfigType);
        typeCache.SnapConfigType.GetField("allowedType").SetValue(config, typeCache.ParseEquipmentType(allowedTypeName));
        typeCache.SnapConfigType.GetField("snapTarget").SetValue(config, target.transform);

        IList allowedObjects = (IList)typeCache.SimpleSnapZoneType.GetField("allowedObjects").GetValue(zone);
        allowedObjects.Add(config);
        typeCache.SimpleSnapZoneType.GetField("snapTargetTransform").SetValue(zone, target.transform);

        return zone;
    }

    private Component CreatePlug(string name, string objectTypeName, Vector3 position)
    {
        GameObject plugObject = new GameObject(name);
        plugObject.transform.position = position;
        Component plug = plugObject.AddComponent(typeCache.SnapObjectTypeType);
        typeCache.SnapObjectTypeType.GetField("objectType").SetValue(plug, typeCache.ParseEquipmentType(objectTypeName));
        return plug;
    }

    private object InvokeFindNearestValidZone(Component manager, Component plug)
    {
        MethodInfo method = typeCache.SnapZoneManagerType.GetMethod(
            "FindNearestValidZone",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(method, Is.Not.Null);
        return method.Invoke(manager, new object[] { plug });
    }

    private sealed class TypeCache
    {
        public TypeCache()
        {
            SnapZoneManagerType = FindType("TryAR.Snap.SnapZoneManager");
            SimpleSnapZoneType = FindType("TryAR.Snap.SimpleSnapZone");
            SnapObjectTypeType = FindType("TryAR.Snap.SnapObjectType");
            EquipmentType = FindType("TryAR.Snap.EquipmentType");
            SnapConfigType = SimpleSnapZoneType.GetNestedType("SnapConfig");
            Assert.That(SnapConfigType, Is.Not.Null);
        }

        public Type SnapZoneManagerType { get; }
        public Type SimpleSnapZoneType { get; }
        public Type SnapObjectTypeType { get; }
        public Type EquipmentType { get; }
        public Type SnapConfigType { get; }

        public object ParseEquipmentType(string name)
        {
            return Enum.Parse(EquipmentType, name);
        }

        private static Type FindType(string fullName)
        {
            Type type = AppDomain.CurrentDomain
                .GetAssemblies()
                .SelectMany(assembly => assembly.GetTypes())
                .FirstOrDefault(candidate => candidate.FullName == fullName || candidate.Name == fullName);

            Assert.That(type, Is.Not.Null, $"Type '{fullName}' was not found.");
            return type;
        }
    }
}
#endif
