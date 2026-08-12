using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

public class TrackingDebugUIAdjustmentTests
{
    private readonly System.Collections.Generic.List<GameObject> _createdObjects = new System.Collections.Generic.List<GameObject>();

    [TearDown]
    public void TearDown()
    {
        object currentSettings = GetStaticProperty("TryAR.MarkerTracking.TrackingDebugSettings", "Instance", failIfMissing: false);
        Invoke(currentSettings, "ClearLegacyPlayerPrefs", allowMissingTarget: true);

        foreach (GameObject obj in _createdObjects)
        {
            if (obj != null)
            {
                UnityEngine.Object.DestroyImmediate(obj);
            }
        }

        _createdObjects.Clear();
    }

    [Test]
    public void AdjustmentButtons_MoveSelectedMarkerPositionAndRotation()
    {
        object settings = CreateComponent("TryAR.MarkerTracking.TrackingDebugSettings", "TrackingDebugSettings");
        object ui = CreateComponent("TryAR.MarkerTracking.TrackingDebugUI", "TrackingDebugUI");

        Invoke(ui, "AddMarkerId", 7);
        Invoke(ui, "AdjustSelectedMarkerPosition", Vector3.right);
        Invoke(ui, "AdjustSelectedMarkerRotation", Vector3.up);

        object markerSettings = Invoke(settings, "GetSettingsForMarker", 7);
        Vector3 positionOffset = (Vector3)markerSettings.GetType().GetField("positionOffset").GetValue(markerSettings);
        Vector3 rotationOffset = (Vector3)markerSettings.GetType().GetField("rotationOffset").GetValue(markerSettings);

        Assert.That(positionOffset.x, Is.EqualTo(0.005f).Within(0.0001f));
        Assert.That(rotationOffset.y, Is.EqualTo(1f).Within(0.0001f));
    }

    [Test]
    public void ResetButtons_ClearSelectedAndGlobalOffsets()
    {
        object settings = CreateComponent("TryAR.MarkerTracking.TrackingDebugSettings", "TrackingDebugSettings");
        object ui = CreateComponent("TryAR.MarkerTracking.TrackingDebugUI", "TrackingDebugUI");

        Invoke(ui, "AddMarkerId", 2);
        Invoke(ui, "AdjustSelectedMarkerPosition", Vector3.forward);
        Invoke(ui, "AdjustSelectedMarkerRotation", Vector3.right);

        Invoke(ui, "ResetSelectedMarkerOffset");
        object markerSettings = Invoke(settings, "GetSettingsForMarker", 2);
        Vector3 positionOffset = (Vector3)markerSettings.GetType().GetField("positionOffset").GetValue(markerSettings);
        Vector3 rotationOffset = (Vector3)markerSettings.GetType().GetField("rotationOffset").GetValue(markerSettings);

        Assert.That(positionOffset, Is.EqualTo(Vector3.zero));
        Assert.That(rotationOffset, Is.EqualTo(Vector3.zero));

        Invoke(ui, "AdjustSelectedMarkerPosition", Vector3.up);
        Invoke(ui, "AdjustSelectedMarkerRotation", Vector3.forward);
        Invoke(ui, "ResetAllTrackingOffsets");

        positionOffset = (Vector3)markerSettings.GetType().GetField("positionOffset").GetValue(markerSettings);
        rotationOffset = (Vector3)markerSettings.GetType().GetField("rotationOffset").GetValue(markerSettings);

        Assert.That(positionOffset, Is.EqualTo(Vector3.zero));
        Assert.That(rotationOffset, Is.EqualTo(Vector3.zero));
    }

    [Test]
    public void LogCurrentSettings_DoesNotThrow()
    {
        object settings = CreateComponent("TryAR.MarkerTracking.TrackingDebugSettings", "TrackingDebugSettings");
        Invoke(settings, "SetRotationOffset", 4, new Vector3(10f, 20f, 30f));
        Invoke(settings, "SetPositionOffset", 4, new Vector3(0.1f, 0.2f, 0.3f));

        // 永続化はせず、現在値を Inspector 転記用にログ出力するだけ。
        Assert.DoesNotThrow(() => Invoke(settings, "LogCurrentSettings"));
    }

    [Test]
    public void RotationSliders_UpdateSelectedMarkerRotation()
    {
        object settings = CreateComponent("TryAR.MarkerTracking.TrackingDebugSettings", "TrackingDebugSettings");
        object ui = CreateComponent("TryAR.MarkerTracking.TrackingDebugUI", "TrackingDebugUI");
        Slider rotXSlider = CreateSlider("RotXSlider");
        Slider rotYSlider = CreateSlider("RotYSlider");
        Slider rotZSlider = CreateSlider("RotZSlider");

        SetPrivateField(ui, "_rotXSlider", rotXSlider);
        SetPrivateField(ui, "_rotYSlider", rotYSlider);
        SetPrivateField(ui, "_rotZSlider", rotZSlider);

        Invoke(ui, "InitializeUI");
        Invoke(ui, "AddMarkerId", 8);

        rotXSlider.value = 11f;
        rotYSlider.value = 22f;
        rotZSlider.value = 33f;

        object markerSettings = Invoke(settings, "GetSettingsForMarker", 8);
        Vector3 rotationOffset = (Vector3)markerSettings.GetType().GetField("rotationOffset").GetValue(markerSettings);
        Assert.That(rotationOffset, Is.EqualTo(new Vector3(11f, 22f, 33f)));
    }

    [Test]
    public void InitializeUI_CreatesRotationSlidersWhenExistingPanelIsMissingThem()
    {
        object ui = CreateComponent("TryAR.MarkerTracking.TrackingDebugUI", "TrackingDebugUI");
        GameObject panel = new GameObject("TrackingDebugPanel");
        _createdObjects.Add(panel);
        GameObject container = new GameObject("Container");
        container.transform.SetParent(panel.transform, false);
        GameObject rotationLabelObject = new GameObject("RotationOffsetLabel");
        rotationLabelObject.transform.SetParent(container.transform, false);
        Component rotationLabel = rotationLabelObject.AddComponent(FindType("TMPro.TextMeshProUGUI"));

        SetPrivateField(ui, "_uiPanel", panel);
        SetPrivateField(ui, "_rotationLabel", rotationLabel);

        Invoke(ui, "InitializeUI");

        Assert.That(container.transform.Find("RotXSliderRow/RotXSlider"), Is.Not.Null);
        Assert.That(container.transform.Find("RotYSliderRow/RotYSlider"), Is.Not.Null);
        Assert.That(container.transform.Find("RotZSliderRow/RotZSlider"), Is.Not.Null);
        Assert.That(GetPrivateField(ui, "_rotXSlider"), Is.Not.Null);
        Assert.That(GetPrivateField(ui, "_rotYSlider"), Is.Not.Null);
        Assert.That(GetPrivateField(ui, "_rotZSlider"), Is.Not.Null);
    }

    private object CreateComponent(string typeName, string objectName)
    {
        Type type = FindType(typeName);
        GameObject obj = new GameObject(objectName);
        _createdObjects.Add(obj);
        return obj.AddComponent(type);
    }

    private Slider CreateSlider(string objectName)
    {
        GameObject obj = new GameObject(objectName);
        _createdObjects.Add(obj);
        return obj.AddComponent<Slider>();
    }

    private static Type FindType(string typeName)
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type type = assembly.GetType(typeName);
            if (type != null)
            {
                return type;
            }
        }

        Assert.Fail($"{typeName} should exist.");
        return null;
    }

    private static object Invoke(object target, string methodName, params object[] args)
    {
        return Invoke(target, methodName, allowMissingTarget: false, args: args);
    }

    private static object Invoke(object target, string methodName, bool allowMissingTarget, params object[] args)
    {
        if (target == null)
        {
            if (allowMissingTarget)
            {
                return null;
            }

            Assert.Fail($"{methodName} target should exist.");
        }

        MethodInfo method = target.GetType().GetMethod(
            methodName,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        Assert.That(method, Is.Not.Null, $"{methodName} should exist.");
        return method.Invoke(target, args);
    }

    private static object GetStaticProperty(string typeName, string propertyName, bool failIfMissing = true)
    {
        PropertyInfo property = FindType(typeName).GetProperty(propertyName, BindingFlags.Static | BindingFlags.Public);
        Assert.That(property, Is.Not.Null, $"{propertyName} should exist.");
        object value = property.GetValue(null);
        if (failIfMissing)
        {
            Assert.That(value, Is.Not.Null, $"{propertyName} should not be null.");
        }

        return value;
    }

    private static object GetProperty(object target, string propertyName)
    {
        PropertyInfo property = target.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public);
        Assert.That(property, Is.Not.Null, $"{propertyName} should exist.");
        return property.GetValue(target);
    }

    private static void SetPrivateField(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"{fieldName} should exist.");
        field.SetValue(target, value);
    }

    private static object GetPrivateField(object target, string fieldName)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"{fieldName} should exist.");
        return field.GetValue(target);
    }
}
