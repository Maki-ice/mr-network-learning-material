#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TryAR.EditorTools
{
    public sealed class PlugScaleBatchUpdater : EditorWindow
    {
        public const float RecommendedCommonScale = 0.70f;
        public const float RecommendedLanScale = 0.012f;
        public const float RecommendedOpticalFiberScale = 0.03f;

        private static readonly string[] BasePlugPrefabPaths =
        {
            PlugPrefabFamilyBuilder.LanFamily.BasePath,
            PlugPrefabFamilyBuilder.OpticalFiberFamily.BasePath
        };

        [SerializeField] private float _lanScale = RecommendedLanScale;
        [SerializeField] private float _opticalFiberScale = RecommendedOpticalFiberScale;
        [SerializeField] private bool _includeLan = true;
        [SerializeField] private bool _includeOpticalFiber = true;
        private Vector2 _scroll;

        public static IReadOnlyList<string> ScaleTargetPrefabPaths => BasePlugPrefabPaths;

        [MenuItem("Tools/TryAR/Plug Scale Batch Updater")]
        public static void OpenWindow()
        {
            PlugScaleBatchUpdater window = GetWindow<PlugScaleBatchUpdater>("Plug Scale");
            window.minSize = new Vector2(420f, 320f);
            window.Show();
        }

        [MenuItem("Tools/TryAR/Apply Recommended Plug Scale Common 0.70")]
        public static void ApplyRecommendedCommonPlugScale()
        {
            ApplyFamilyScale(PlugPrefabFamilyBuilder.LanFamily, RecommendedCommonScale);
            ApplyFamilyScale(PlugPrefabFamilyBuilder.OpticalFiberFamily, RecommendedCommonScale);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Tools/TryAR/Apply Recommended LAN Plug Scale 0.012")]
        public static void ApplyRecommendedLanPlugScale()
        {
            ApplyFamilyScale(PlugPrefabFamilyBuilder.LanFamily, RecommendedLanScale);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Tools/TryAR/Apply Recommended OpticalFiber Plug Scale 0.03")]
        public static void ApplyRecommendedOpticalFiberPlugScale()
        {
            ApplyFamilyScale(PlugPrefabFamilyBuilder.OpticalFiberFamily, RecommendedOpticalFiberScale);
            AssetDatabase.SaveAssets();
        }

        private void OnGUI()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            EditorGUILayout.LabelField("ExerciseScene4 Base Plug Scale Updater", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Updates only Base_*Plug prefab VisualRoot scales. Real and Ghost prefabs inherit the same base visual and are not scaled directly.",
                MessageType.Info);

            _includeLan = EditorGUILayout.ToggleLeft("LAN Base Plug", _includeLan);
            using (new EditorGUI.DisabledScope(!_includeLan))
            {
                _lanScale = EditorGUILayout.FloatField("LAN VisualRoot Scale", _lanScale);
            }

            _includeOpticalFiber = EditorGUILayout.ToggleLeft("OpticalFiber Base Plug", _includeOpticalFiber);
            using (new EditorGUI.DisabledScope(!_includeOpticalFiber))
            {
                _opticalFiberScale = EditorGUILayout.FloatField("OpticalFiber VisualRoot Scale", _opticalFiberScale);
            }

            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("LAN 0.012"))
                {
                    _lanScale = RecommendedLanScale;
                    _includeLan = true;
                }

                if (GUILayout.Button("Optical 0.03"))
                {
                    _opticalFiberScale = RecommendedOpticalFiberScale;
                    _includeOpticalFiber = true;
                }

                if (GUILayout.Button("Common 0.70"))
                {
                    _lanScale = RecommendedCommonScale;
                    _opticalFiberScale = RecommendedCommonScale;
                    _includeLan = true;
                    _includeOpticalFiber = true;
                }
            }

            EditorGUILayout.Space();
            if (GUILayout.Button("Apply Base Plug Scale"))
            {
                if (_includeLan)
                {
                    ApplyFamilyScale(PlugPrefabFamilyBuilder.LanFamily, _lanScale);
                }

                if (_includeOpticalFiber)
                {
                    ApplyFamilyScale(PlugPrefabFamilyBuilder.OpticalFiberFamily, _opticalFiberScale);
                }

                AssetDatabase.SaveAssets();
            }

            EditorGUILayout.EndScrollView();
        }

        public static bool ApplyFamilyScale(PlugPrefabFamily family, float visualRootScale)
        {
            if (!File.Exists(family.BasePath))
            {
                Debug.LogWarning($"[PlugScaleBatchUpdater] Base plug prefab not found, skipped: {family.BasePath}");
                return false;
            }

            GameObject contents = PrefabUtility.LoadPrefabContents(family.BasePath);
            if (contents == null)
            {
                Debug.LogWarning($"[PlugScaleBatchUpdater] Base plug prefab not found, skipped: {family.BasePath}");
                return false;
            }

            try
            {
                Transform visualRoot = contents.transform.Find(PlugPrefabFamilyBuilder.VisualRootName);
                if (visualRoot == null)
                {
                    Debug.LogWarning($"[PlugScaleBatchUpdater] VisualRoot not found, skipped: {family.BasePath}");
                    return false;
                }

                visualRoot.localScale = Vector3.one * visualRootScale;
                PrefabUtility.SaveAsPrefabAsset(contents, family.BasePath);
                Debug.Log($"[PlugScaleBatchUpdater] Applied {visualRootScale:0.###} to {family.BasePath} VisualRoot.");
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }
    }
}
#endif
