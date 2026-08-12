#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;

public sealed class PlugScaleBatchUpdaterTests
{
    [Test]
    public void RecommendedScalesMatchCurrentBasePrefabValues()
    {
        Type updaterType = FindType("TryAR.EditorTools.PlugScaleBatchUpdater");

        Assert.That(GetStaticFloat(updaterType, "RecommendedLanScale"), Is.EqualTo(0.012f).Within(0.0005f));
        Assert.That(GetStaticFloat(updaterType, "RecommendedOpticalFiberScale"), Is.EqualTo(0.03f).Within(0.0005f));
        Assert.That(GetStaticFloat(updaterType, "RecommendedCommonScale"), Is.EqualTo(0.70f).Within(0.0005f));
    }

    [Test]
    public void RecommendedScaleMenuItemsShowTheValuesTheyApply()
    {
        Type updaterType = FindType("TryAR.EditorTools.PlugScaleBatchUpdater");

        AssertMenuPath(
            updaterType,
            "ApplyRecommendedLanPlugScale",
            "Tools/TryAR/Apply Recommended LAN Plug Scale 0.012");
        AssertMenuPath(
            updaterType,
            "ApplyRecommendedOpticalFiberPlugScale",
            "Tools/TryAR/Apply Recommended OpticalFiber Plug Scale 0.03");
    }

    [Test]
    public void ScaleTargetsAreOnlyBasePlugPrefabs()
    {
        Type updaterType = FindType("TryAR.EditorTools.PlugScaleBatchUpdater");
        IReadOnlyList<string> targetPaths = GetStaticStringList(updaterType, "ScaleTargetPrefabPaths");

        CollectionAssert.AreEquivalent(
            new[]
            {
                GetPlugFamilyPath("LanFamily", "BasePath"),
                GetPlugFamilyPath("OpticalFiberFamily", "BasePath")
            },
            targetPaths);

        foreach (string targetPath in targetPaths)
        {
            StringAssert.Contains("/Base_", targetPath);
            StringAssert.DoesNotContain("/Real_", targetPath);
            StringAssert.DoesNotContain("/Ghost_", targetPath);
            StringAssert.DoesNotContain("LAN_Cable", targetPath);
            StringAssert.DoesNotContain("OpticalFiber.prefab", targetPath);
        }
    }

    [Test]
    public void PlugFamiliesUseBaseRealGhostPaths()
    {
        Assert.That(GetPlugFamilyPath("LanFamily", "BasePath"), Is.EqualTo("Assets/Prefabs/ExerciseScene4/PlugPrefabs/Base_LANPlug.prefab"));
        Assert.That(GetPlugFamilyPath("LanFamily", "RealPath"), Is.EqualTo("Assets/Prefabs/ExerciseScene4/PlugPrefabs/Real_LANPlug.prefab"));
        Assert.That(GetPlugFamilyPath("LanFamily", "GhostPath"), Is.EqualTo("Assets/Prefabs/ExerciseScene4/PlugPrefabs/Ghost_LANPlug.prefab"));

        Assert.That(GetPlugFamilyPath("OpticalFiberFamily", "BasePath"), Is.EqualTo("Assets/Prefabs/ExerciseScene4/PlugPrefabs/Base_OpticalFiberPlug.prefab"));
        Assert.That(GetPlugFamilyPath("OpticalFiberFamily", "RealPath"), Is.EqualTo("Assets/Prefabs/ExerciseScene4/PlugPrefabs/Real_OpticalFiberPlug.prefab"));
        Assert.That(GetPlugFamilyPath("OpticalFiberFamily", "GhostPath"), Is.EqualTo("Assets/Prefabs/ExerciseScene4/PlugPrefabs/Ghost_OpticalFiberPlug.prefab"));
    }

    [Test]
    public void MainWindowMenuItemUsesDocumentedPath()
    {
        Type updaterType = FindType("TryAR.EditorTools.PlugScaleBatchUpdater");
        MethodInfo method = updaterType.GetMethod(
            "OpenWindow",
            BindingFlags.Public | BindingFlags.Static);

        Assert.That(method, Is.Not.Null);
        var menuItem = method.GetCustomAttribute<MenuItem>();
        Assert.That(menuItem, Is.Not.Null);
        Assert.That(menuItem.menuItem, Is.EqualTo("Tools/TryAR/Plug Scale Batch Updater"));
    }

    private static float GetStaticFloat(Type type, string name)
    {
        FieldInfo field = type.GetField(name, BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);
        Assert.That(field, Is.Not.Null, $"Field '{name}' was not found on {type.FullName}.");
        return (float)field.GetRawConstantValue();
    }

    private static void AssertMenuPath(Type type, string methodName, string expectedPath)
    {
        MethodInfo method = type.GetMethod(methodName, BindingFlags.Public | BindingFlags.Static);
        Assert.That(method, Is.Not.Null, $"Method '{methodName}' was not found on {type.FullName}.");
        var menuItem = method.GetCustomAttribute<MenuItem>();
        Assert.That(menuItem, Is.Not.Null, $"MenuItem was not found on {methodName}.");
        Assert.That(menuItem.menuItem, Is.EqualTo(expectedPath));
    }

    private static IReadOnlyList<string> GetStaticStringList(Type type, string name)
    {
        PropertyInfo property = type.GetProperty(name, BindingFlags.Public | BindingFlags.Static);
        Assert.That(property, Is.Not.Null, $"Property '{name}' was not found on {type.FullName}.");
        return ((IEnumerable<string>)property.GetValue(null)).ToArray();
    }

    private static string GetPlugFamilyPath(string familyFieldName, string pathPropertyName)
    {
        Type builderType = FindType("TryAR.EditorTools.PlugPrefabFamilyBuilder");
        FieldInfo field = builderType.GetField(familyFieldName, BindingFlags.Public | BindingFlags.Static);
        Assert.That(field, Is.Not.Null, $"Field '{familyFieldName}' was not found on {builderType.FullName}.");

        object family = field.GetValue(null);
        PropertyInfo property = family.GetType().GetProperty(pathPropertyName, BindingFlags.Public | BindingFlags.Instance);
        Assert.That(property, Is.Not.Null, $"Property '{pathPropertyName}' was not found on {family.GetType().FullName}.");
        return (string)property.GetValue(family);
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
#endif
