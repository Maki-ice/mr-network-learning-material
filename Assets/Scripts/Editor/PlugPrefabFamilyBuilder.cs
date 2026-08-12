#if UNITY_EDITOR
using System.IO;
using Oculus.Interaction;
using TryAR.Snap;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TryAR.EditorTools
{
    public readonly struct PlugPrefabFamily
    {
        public PlugPrefabFamily(
            string displayName,
            string basePath,
            string realPath,
            string ghostPath,
            string sourceVisualPath,
            float visualScale,
            EquipmentType equipmentType)
        {
            DisplayName = displayName;
            BasePath = basePath;
            RealPath = realPath;
            GhostPath = ghostPath;
            SourceVisualPath = sourceVisualPath;
            VisualScale = visualScale;
            EquipmentType = equipmentType;
        }

        public string DisplayName { get; }
        public string BasePath { get; }
        public string RealPath { get; }
        public string GhostPath { get; }
        public string SourceVisualPath { get; }
        public float VisualScale { get; }
        public EquipmentType EquipmentType { get; }
    }

    public static class PlugPrefabFamilyBuilder
    {
        public const string PrefabFolder = "Assets/Prefabs/ExerciseScene4/PlugPrefabs";
        public const string VisualRootName = "VisualRoot";
        public const string BaseVisualInstanceName = "BaseVisual";
        public const string ExerciseScene4Path = "Assets/Scenes/ExerciseScene4.unity";

        private const string LanSourceVisualPath = "Assets/3DModel/LANHead/LAN3.prefab";
        private const string OpticalFiberSourceVisualPath = "Assets/3DModel/OpticalFiberHead/OpticalFiberHead.prefab";
        private const string GhostMaterialPath = PrefabFolder + "/GhostPlugTransparent.mat";

        public static readonly PlugPrefabFamily LanFamily = new PlugPrefabFamily(
            "LAN",
            PrefabFolder + "/Base_LANPlug.prefab",
            PrefabFolder + "/Real_LANPlug.prefab",
            PrefabFolder + "/Ghost_LANPlug.prefab",
            LanSourceVisualPath,
            PlugScaleBatchUpdater.RecommendedLanScale,
            EquipmentType.LAN);

        public static readonly PlugPrefabFamily OpticalFiberFamily = new PlugPrefabFamily(
            "OpticalFiber",
            PrefabFolder + "/Base_OpticalFiberPlug.prefab",
            PrefabFolder + "/Real_OpticalFiberPlug.prefab",
            PrefabFolder + "/Ghost_OpticalFiberPlug.prefab",
            OpticalFiberSourceVisualPath,
            PlugScaleBatchUpdater.RecommendedOpticalFiberScale,
            EquipmentType.OpticalFiber);

        [MenuItem("Tools/TryAR/Rebuild Base Real Ghost Plug Prefabs")]
        public static void RebuildAll()
        {
            EnsurePrefabFolder();
            BuildFamily(LanFamily);
            BuildFamily(OpticalFiberFamily);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[PlugPrefabFamilyBuilder] Rebuilt Base/Real/Ghost plug prefab families.");
        }

        [MenuItem("Tools/TryAR/Migrate ExerciseScene4 Plug References To Base Real Ghost")]
        public static void MigrateExerciseScene4()
        {
            RebuildAll();

            Scene scene = EditorSceneManager.OpenScene(ExerciseScene4Path, OpenSceneMode.Single);
            int changed = 0;
            changed += ReplaceCablePlugReferences(scene, LanFamily, OpticalFiberFamily);
            changed += ReplaceSnapZoneGhostReferences(scene, LanFamily, OpticalFiberFamily);

            if (changed > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            Debug.Log($"[PlugPrefabFamilyBuilder] Migrated ExerciseScene4 plug references. Changed objects: {changed}.");
        }

        public static void BuildFamily(PlugPrefabFamily family)
        {
            GameObject basePrefab = BuildBasePrefab(family);
            PrefabUtility.SaveAsPrefabAsset(basePrefab, family.BasePath);
            Object.DestroyImmediate(basePrefab);

            GameObject realPrefab = BuildRolePrefab(family, isRealPlug: true);
            PrefabUtility.SaveAsPrefabAsset(realPrefab, family.RealPath);
            Object.DestroyImmediate(realPrefab);

            GameObject ghostPrefab = BuildRolePrefab(family, isRealPlug: false);
            PrefabUtility.SaveAsPrefabAsset(ghostPrefab, family.GhostPath);
            Object.DestroyImmediate(ghostPrefab);
        }

        private static GameObject BuildBasePrefab(PlugPrefabFamily family)
        {
            GameObject sourcePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(family.SourceVisualPath);
            if (sourcePrefab == null)
            {
                throw new FileNotFoundException($"Source visual prefab not found: {family.SourceVisualPath}");
            }

            GameObject root = new GameObject(Path.GetFileNameWithoutExtension(family.BasePath));
            GameObject visualRoot = new GameObject(VisualRootName);
            visualRoot.transform.SetParent(root.transform, false);
            visualRoot.transform.localScale = Vector3.one * family.VisualScale;

            GameObject sourceInstance = PrefabUtility.InstantiatePrefab(sourcePrefab) as GameObject;
            if (sourceInstance == null)
            {
                Object.DestroyImmediate(root);
                throw new MissingReferenceException($"Could not instantiate source visual prefab: {family.SourceVisualPath}");
            }

            sourceInstance.name = family.DisplayName + "_Visual";
            sourceInstance.transform.SetParent(visualRoot.transform, false);
            StripFunctionalComponents(sourceInstance);
            return root;
        }

        private static GameObject BuildRolePrefab(PlugPrefabFamily family, bool isRealPlug)
        {
            GameObject basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(family.BasePath);
            if (basePrefab == null)
            {
                throw new FileNotFoundException($"Base plug prefab not found: {family.BasePath}");
            }

            string rolePrefix = isRealPlug ? "Real" : "Ghost";
            string prefabPath = isRealPlug ? family.RealPath : family.GhostPath;
            GameObject root = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
            root.transform.localScale = Vector3.one;

            GameObject baseInstance = PrefabUtility.InstantiatePrefab(basePrefab) as GameObject;
            if (baseInstance == null)
            {
                Object.DestroyImmediate(root);
                throw new MissingReferenceException($"Could not instantiate base plug prefab: {family.BasePath}");
            }

            baseInstance.name = BaseVisualInstanceName;
            baseInstance.transform.SetParent(root.transform, false);

            if (isRealPlug)
            {
                AddRealPlugComponents(root, family);
            }
            else
            {
                ApplyGhostPresentation(root);
            }

            root.name = rolePrefix + "_" + family.DisplayName + "Plug";
            return root;
        }

        private static void AddRealPlugComponents(GameObject root, PlugPrefabFamily family)
        {
            Rigidbody rigidbody = root.AddComponent<Rigidbody>();
            rigidbody.useGravity = false;

            BoxCollider collider = root.AddComponent<BoxCollider>();
            Bounds bounds = CalculateRendererBounds(root);
            if (bounds.size != Vector3.zero)
            {
                collider.center = root.transform.InverseTransformPoint(bounds.center);
                collider.size = bounds.size;
            }
            else
            {
                collider.size = new Vector3(0.06f, 0.03f, 0.03f);
            }

            root.AddComponent<Grabbable>();
            SnapObjectType snapObjectType = root.AddComponent<SnapObjectType>();
            snapObjectType.objectType = family.EquipmentType;
            root.AddComponent<CableConnectorIdentity>();
        }

        private static void ApplyGhostPresentation(GameObject root)
        {
            foreach (Collider collider in root.GetComponentsInChildren<Collider>(true))
            {
                Object.DestroyImmediate(collider);
            }

            foreach (Rigidbody rigidbody in root.GetComponentsInChildren<Rigidbody>(true))
            {
                Object.DestroyImmediate(rigidbody);
            }

            Material ghostMaterial = GetOrCreateGhostMaterial();
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var materials = new Material[renderer.sharedMaterials.Length];
                for (int i = 0; i < materials.Length; i++)
                {
                    materials[i] = ghostMaterial;
                }

                renderer.sharedMaterials = materials;
            }
        }

        private static Material GetOrCreateGhostMaterial()
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(GhostMaterialPath);
            if (material != null)
            {
                return material;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            material = new Material(shader);
            material.name = "GhostPlugTransparent";
            material.color = new Color(0.2f, 0.8f, 1f, 0.35f);
            AssetDatabase.CreateAsset(material, GhostMaterialPath);
            return material;
        }

        private static void StripFunctionalComponents(GameObject root)
        {
            foreach (CableConnectorIdentity component in root.GetComponentsInChildren<CableConnectorIdentity>(true))
            {
                Object.DestroyImmediate(component);
            }

            foreach (SnapObjectType component in root.GetComponentsInChildren<SnapObjectType>(true))
            {
                Object.DestroyImmediate(component);
            }

            foreach (Grabbable component in root.GetComponentsInChildren<Grabbable>(true))
            {
                Object.DestroyImmediate(component);
            }

            foreach (Rigidbody component in root.GetComponentsInChildren<Rigidbody>(true))
            {
                Object.DestroyImmediate(component);
            }

            foreach (Collider component in root.GetComponentsInChildren<Collider>(true))
            {
                Object.DestroyImmediate(component);
            }
        }

        private static Bounds CalculateRendererBounds(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                return new Bounds(root.transform.position, Vector3.zero);
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            return bounds;
        }

        private static int ReplaceCablePlugReferences(Scene scene, PlugPrefabFamily lanFamily, PlugPrefabFamily opticalFiberFamily)
        {
            GameObject lanRealPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(lanFamily.RealPath);
            GameObject opticalRealPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(opticalFiberFamily.RealPath);
            int changed = 0;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (NetworkCableIdentity cable in root.GetComponentsInChildren<NetworkCableIdentity>(true))
                {
                    GameObject prefab = cable.cableType == CableType.Optical ? opticalRealPrefab : lanRealPrefab;
                    changed += ReplacePlugReference(cable, true, prefab);
                    changed += ReplacePlugReference(cable, false, prefab);
                }
            }

            return changed;
        }

        private static int ReplacePlugReference(NetworkCableIdentity cable, bool isPlugA, GameObject prefab)
        {
            GameObject oldPlug = isPlugA ? cable.plugA : cable.plugB;
            if (oldPlug == null || prefab == null)
            {
                return 0;
            }

            GameObject newPlug = PrefabUtility.InstantiatePrefab(prefab, oldPlug.transform.parent) as GameObject;
            if (newPlug == null)
            {
                return 0;
            }

            newPlug.name = oldPlug.name;
            newPlug.transform.localPosition = oldPlug.transform.localPosition;
            newPlug.transform.localRotation = oldPlug.transform.localRotation;
            newPlug.transform.localScale = Vector3.one;

            CableConnectorIdentity connectorIdentity = newPlug.GetComponent<CableConnectorIdentity>();
            if (connectorIdentity != null)
            {
                connectorIdentity.parentCable = cable;
            }

            if (isPlugA)
            {
                cable.plugA = newPlug;
            }
            else
            {
                cable.plugB = newPlug;
            }

            Object.DestroyImmediate(oldPlug);
            return 1;
        }

        private static int ReplaceSnapZoneGhostReferences(Scene scene, PlugPrefabFamily lanFamily, PlugPrefabFamily opticalFiberFamily)
        {
            GameObject lanGhostPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(lanFamily.GhostPath);
            GameObject opticalGhostPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(opticalFiberFamily.GhostPath);
            int changed = 0;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (SimpleSnapZone snapZone in root.GetComponentsInChildren<SimpleSnapZone>(true))
                {
                    foreach (SimpleSnapZone.SnapConfig config in snapZone.allowedObjects)
                    {
                        GameObject prefab = GetGhostPrefabForType(config.allowedType, lanGhostPrefab, opticalGhostPrefab);
                        if (prefab == null || config.visualGhost == null)
                        {
                            continue;
                        }

                        GameObject oldGhost = config.visualGhost;
                        GameObject newGhost = PrefabUtility.InstantiatePrefab(prefab, oldGhost.transform.parent) as GameObject;
                        if (newGhost == null)
                        {
                            continue;
                        }

                        newGhost.name = oldGhost.name;
                        newGhost.transform.localPosition = oldGhost.transform.localPosition;
                        newGhost.transform.localRotation = oldGhost.transform.localRotation;
                        newGhost.transform.localScale = Vector3.one;
                        newGhost.SetActive(oldGhost.activeSelf);
                        config.visualGhost = newGhost;
                        Object.DestroyImmediate(oldGhost);
                        changed++;
                    }
                }
            }

            return changed;
        }

        private static GameObject GetGhostPrefabForType(EquipmentType type, GameObject lanGhostPrefab, GameObject opticalGhostPrefab)
        {
            if (type == EquipmentType.LAN || type == EquipmentType.Cable)
            {
                return lanGhostPrefab;
            }

            if (type == EquipmentType.OpticalFiber)
            {
                return opticalGhostPrefab;
            }

            return null;
        }

        private static void EnsurePrefabFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
            {
                AssetDatabase.CreateFolder("Assets", "Prefabs");
            }

            if (!AssetDatabase.IsValidFolder("Assets/Prefabs/ExerciseScene4"))
            {
                AssetDatabase.CreateFolder("Assets/Prefabs", "ExerciseScene4");
            }

            if (!AssetDatabase.IsValidFolder(PrefabFolder))
            {
                AssetDatabase.CreateFolder("Assets/Prefabs/ExerciseScene4", "PlugPrefabs");
            }
        }
    }
}
#endif
