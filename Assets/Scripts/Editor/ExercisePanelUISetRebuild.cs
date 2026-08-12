#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TryAR.EditorTools
{
    /// <summary>
    /// ExercisePanel のボタンを Meta 公式 UISet プレハブのインスタンスへ差し替えるための支援ツール。
    /// 既存ボタンの名前・RectTransform・ラベル文言・他コンポーネントからの参照配線を保持したまま、
    /// UISet プレハブインスタンスへ置き換える。
    /// まずは FinishButton のみを対象としたパイロットを提供する。
    /// </summary>
    public static class ExercisePanelUISetRebuild
    {
        private const string PrimaryButtonPrefabPath =
            "Assets/TextMesh Pro/UISet/Prefabs/Button/UnityUIButtonBased/PrimaryButton_IconAndLabel_UnityUIButton.prefab";
        private const string SecondaryButtonPrefabPath =
            "Assets/TextMesh Pro/UISet/Prefabs/Button/UnityUIButtonBased/SecondaryButton_IconAndLabel_UnityUIButton.prefab";

        [MenuItem("Tools/TryAR/UI/Pilot Rebuild FinishButton As UISet")]
        public static void PilotRebuildFinishButton()
        {
            SwapButtonWithUISetPrefab("FinishButton", PrimaryButtonPrefabPath);
        }

        /// <summary>
        /// FinishButton 以外の ExercisePanel 系ボタンをまとめて UISet プレハブへ差し替える。
        /// CheckButton/AIHintButton/EndButton を対象とする。
        /// </summary>
        [MenuItem("Tools/TryAR/UI/Rebuild Remaining ExercisePanel Buttons As UISet")]
        public static void RebuildRemainingButtons()
        {
            SwapButtonWithUISetPrefab("CheckButton", PrimaryButtonPrefabPath);
            SwapButtonWithUISetPrefab("AIHintButton", SecondaryButtonPrefabPath);
            SwapButtonWithUISetPrefab("EndButton", SecondaryButtonPrefabPath);
        }

        /// <summary>
        /// UISet ボタンに含まれる既定のアイコン（カート）とサブタイトルを整理する。
        /// 対象ボタンの Icon を非表示にし、Subtitle のテキストを空にする。
        /// EndButton のラベルは「スタートに戻る」に設定する。
        /// </summary>
        [MenuItem("Tools/TryAR/UI/Cleanup UISet Buttons (Hide Icon, Clear Subtitle)")]
        public static void CleanupUISetButtons()
        {
            Scene scene = SceneManager.GetActiveScene();
            string[] buttonNames = { "FinishButton", "CheckButton", "AIHintButton", "EndButton" };
            int changed = 0;

            foreach (string name in buttonNames)
            {
                GameObject go = FindInScene(scene, name);
                if (go == null)
                {
                    Debug.LogWarning($"[UISetCleanup] Button '{name}' not found.");
                    continue;
                }

                Transform icon = FindChildTransform(go.transform, "Icon");
                if (icon != null && icon.gameObject.activeSelf)
                {
                    Undo.RecordObject(icon.gameObject, "Hide UISet button icon");
                    icon.gameObject.SetActive(false);
                    EditorUtility.SetDirty(icon.gameObject);
                    changed++;
                }

                Transform subtitle = FindChildTransform(go.transform, "Subtitle");
                if (subtitle != null)
                {
                    TextMeshProUGUI subtitleText = subtitle.GetComponent<TextMeshProUGUI>();
                    if (subtitleText != null && !string.IsNullOrEmpty(subtitleText.text))
                    {
                        Undo.RecordObject(subtitleText, "Clear UISet button subtitle");
                        subtitleText.text = string.Empty;
                        EditorUtility.SetDirty(subtitleText);
                        changed++;
                    }
                }
            }

            GameObject endButton = FindInScene(scene, "EndButton");
            if (endButton != null)
            {
                SetLabel(endButton, "スタートに戻る");
                changed++;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[UISetCleanup] Done. Updated {changed} item(s) across UISet buttons.");
        }

        private static Transform FindChildTransform(Transform root, string name)
        {
            return FindChild(root, name);
        }

        /// <summary>
        /// ExercisePanel / FeedbackPanel のボタンサイズを統一する。
        /// 各ボタンを所属パネルの内側幅いっぱい＋共通の高さに揃える。
        /// </summary>
        [MenuItem("Tools/TryAR/UI/Normalize ExercisePanel Button Sizes")]
        public static void NormalizeButtonSizes()
        {
            Scene scene = SceneManager.GetActiveScene();
            string[] buttonNames = { "FinishButton", "CheckButton", "AIHintButton", "EndButton" };
            const float buttonHeight = 140f;
            const float labelFontSize = 40f;
            int changed = 0;

            foreach (string name in buttonNames)
            {
                GameObject go = FindInScene(scene, name);
                if (go == null)
                {
                    Debug.LogWarning($"[UISetNormalize] Button '{name}' not found.");
                    continue;
                }

                RectTransform rect = go.GetComponent<RectTransform>();
                if (rect == null)
                {
                    continue;
                }

                float width = 480f;
                Transform panel = go.transform.parent;
                if (panel != null)
                {
                    RectTransform panelRect = panel.GetComponent<RectTransform>();
                    VerticalLayoutGroup vlg = panel.GetComponent<VerticalLayoutGroup>();
                    if (panelRect != null)
                    {
                        float horizontalPadding = vlg != null ? vlg.padding.left + vlg.padding.right : 48f;
                        width = Mathf.Max(160f, panelRect.rect.width - horizontalPadding);
                    }
                }

                Undo.RecordObject(rect, "Normalize button size");
                rect.sizeDelta = new Vector2(width, buttonHeight);
                EditorUtility.SetDirty(rect);

                LayoutElement layoutElement = go.GetComponent<LayoutElement>();
                if (layoutElement != null)
                {
                    Undo.RecordObject(layoutElement, "Normalize button size");
                    layoutElement.minWidth = width;
                    layoutElement.preferredWidth = width;
                    layoutElement.minHeight = buttonHeight;
                    layoutElement.preferredHeight = buttonHeight;
                    EditorUtility.SetDirty(layoutElement);
                }

                Transform labelTransform = FindChild(go.transform, "Label");
                if (labelTransform != null)
                {
                    TextMeshProUGUI label = labelTransform.GetComponent<TextMeshProUGUI>();
                    if (label != null)
                    {
                        Undo.RecordObject(label, "Normalize button label size");
                        label.enableAutoSizing = false;
                        label.fontSize = labelFontSize;
                        EditorUtility.SetDirty(label);
                    }
                }

                changed++;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[UISetNormalize] Normalized {changed} button(s) to panel-content width, height={buttonHeight}.");
        }

        /// <summary>
        /// 真ん中の AIHintButton を Primary（白）スタイルへ揃える。
        /// PrimaryButton プレハブへ再差し替えし（サイズ・ラベル・参照・onClick は保持）、
        /// 既定アイコン非表示と Subtitle 空白化を再適用する。
        /// </summary>
        [MenuItem("Tools/TryAR/UI/Make AIHintButton Primary (White)")]
        public static void MakeAIHintButtonPrimary()
        {
            SwapButtonWithUISetPrefab("AIHintButton", PrimaryButtonPrefabPath);
            CleanupUISetButtons();
        }

        /// <summary>
        /// パネル下端にボタンが張り付かないよう、各パネルの VerticalLayoutGroup の
        /// 下余白(bottom padding)を広げ、本文とボタンの間隔(spacing)も少し空ける。
        /// </summary>
        [MenuItem("Tools/TryAR/UI/Adjust Panel Button Spacing")]
        public static void AdjustPanelButtonSpacing()
        {
            Scene scene = SceneManager.GetActiveScene();
            string[] panelNames = { "ProblemPanel", "AIHintPanel", "ConnectionPanel", "AIFeedBackPanel" };
            const int bottomPadding = 48;
            const int spacing = 14;
            int changed = 0;

            foreach (string name in panelNames)
            {
                GameObject go = FindInScene(scene, name);
                if (go == null)
                {
                    Debug.LogWarning($"[UISetSpacing] Panel '{name}' not found.");
                    continue;
                }

                VerticalLayoutGroup vlg = go.GetComponent<VerticalLayoutGroup>();
                if (vlg == null)
                {
                    continue;
                }

                Undo.RecordObject(vlg, "Adjust panel button spacing");
                RectOffset p = vlg.padding;
                vlg.padding = new RectOffset(p.left, p.right, p.top, bottomPadding);
                vlg.spacing = spacing;
                EditorUtility.SetDirty(vlg);
                changed++;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[UISetSpacing] Adjusted {changed} panel(s): bottom padding={bottomPadding}, spacing={spacing}.");
        }

        /// <summary>
        /// アクティブシーン内の指定名ボタンを、UISet プレハブのインスタンスへ差し替える。
        /// </summary>
        public static void SwapButtonWithUISetPrefab(string buttonName, string prefabPath)
        {
            Scene scene = SceneManager.GetActiveScene();

            GameObject oldButtonGo = FindInScene(scene, buttonName);
            if (oldButtonGo == null)
            {
                Debug.LogError($"[UISetRebuild] Button '{buttonName}' not found in scene '{scene.name}'.");
                return;
            }

            Button oldButton = oldButtonGo.GetComponent<Button>();
            if (oldButton == null)
            {
                Debug.LogError($"[UISetRebuild] '{buttonName}' has no Button component.");
                return;
            }

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogError($"[UISetRebuild] Prefab not found: {prefabPath}");
                return;
            }

            // --- 既存ボタンの状態を採取 ---
            Transform parent = oldButtonGo.transform.parent;
            int siblingIndex = oldButtonGo.transform.GetSiblingIndex();
            RectTransform oldRect = oldButtonGo.GetComponent<RectTransform>();
            string label = ExtractLabel(oldButtonGo);
            int oldPersistentCount = oldButton.onClick.GetPersistentEventCount();

            List<ReferenceHolder> references = FindReferencesTo(scene, oldButton, oldButtonGo);

            // --- UISet プレハブをインスタンス化（プレハブリンクを維持） ---
            GameObject newGo = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            Undo.RegisterCreatedObjectUndo(newGo, "Instantiate UISet button");
            newGo.transform.SetParent(parent, false);
            newGo.transform.SetSiblingIndex(siblingIndex);

            RectTransform newRect = newGo.GetComponent<RectTransform>();
            if (newRect != null && oldRect != null)
            {
                newRect.anchorMin = oldRect.anchorMin;
                newRect.anchorMax = oldRect.anchorMax;
                newRect.pivot = oldRect.pivot;
                newRect.anchoredPosition = oldRect.anchoredPosition;
                newRect.sizeDelta = oldRect.sizeDelta;
                newRect.localScale = oldRect.localScale;
                newRect.localRotation = oldRect.localRotation;
            }

            SetLabel(newGo, label);

            Button newButton = newGo.GetComponent<Button>();
            if (newButton == null)
            {
                newButton = newGo.GetComponentInChildren<Button>(true);
            }

            // --- 永続 onClick リスナーをコピー（target が null の破損イベントはスキップ） ---
            int copiedListeners = CopyPersistentVoidListeners(oldButton, newButton, out int skippedListeners);

            // --- 参照を新ボタンへ貼り直す ---
            int repointed = 0;
            foreach (ReferenceHolder holder in references)
            {
                SerializedObject so = new SerializedObject(holder.Component);
                SerializedProperty property = so.FindProperty(holder.PropertyPath);
                if (property == null)
                {
                    continue;
                }

                property.objectReferenceValue = holder.PointsToComponent ? (UnityEngine.Object)newButton : newGo;
                so.ApplyModifiedProperties();
                repointed++;
            }

            string finalName = oldButtonGo.name;
            Undo.DestroyObjectImmediate(oldButtonGo);
            newGo.name = finalName;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log(
                $"[UISetRebuild] Replaced '{buttonName}' with UISet prefab instance. " +
                $"Re-pointed {repointed} reference(s). Copied {copiedListeners} persistent onClick listener(s)" +
                (skippedListeners > 0 ? $" (skipped {skippedListeners} broken/missing-target listener(s))" : "") +
                $". Label='{label}'. Old persistent count was {oldPersistentCount}.");
        }

        /// <summary>
        /// 旧ボタンの永続 onClick リスナー（void・引数なし）を新ボタンへコピーする。
        /// target が null（参照切れ）のリスナーはスキップし、その件数を返す。
        /// </summary>
        private static int CopyPersistentVoidListeners(Button oldButton, Button newButton, out int skipped)
        {
            int copied = 0;
            skipped = 0;
            if (newButton == null)
            {
                return 0;
            }

            int count = oldButton.onClick.GetPersistentEventCount();
            for (int i = 0; i < count; i++)
            {
                UnityEngine.Object target = oldButton.onClick.GetPersistentTarget(i);
                string methodName = oldButton.onClick.GetPersistentMethodName(i);
                if (target == null || string.IsNullOrEmpty(methodName))
                {
                    skipped++;
                    continue;
                }

                MethodInfo method = target.GetType().GetMethod(
                    methodName,
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (method == null || method.GetParameters().Length != 0 || method.ReturnType != typeof(void))
                {
                    skipped++;
                    continue;
                }

                try
                {
                    UnityAction action = (UnityAction)Delegate.CreateDelegate(typeof(UnityAction), target, method);
                    UnityEventTools.AddPersistentListener(newButton.onClick, action);
                    copied++;
                }
                catch
                {
                    skipped++;
                }
            }

            return copied;
        }

        private struct ReferenceHolder
        {
            public Component Component;
            public string PropertyPath;
            public bool PointsToComponent;
        }

        private static List<ReferenceHolder> FindReferencesTo(Scene scene, Button oldButton, GameObject oldGo)
        {
            List<ReferenceHolder> holders = new List<ReferenceHolder>();

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (MonoBehaviour behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (behaviour == null)
                    {
                        continue;
                    }

                    SerializedObject so = new SerializedObject(behaviour);
                    SerializedProperty iterator = so.GetIterator();
                    bool enterChildren = true;
                    while (iterator.NextVisible(enterChildren))
                    {
                        enterChildren = false;
                        if (iterator.propertyType != SerializedPropertyType.ObjectReference)
                        {
                            continue;
                        }

                        UnityEngine.Object value = iterator.objectReferenceValue;
                        if (value == null)
                        {
                            continue;
                        }

                        if (value == oldButton)
                        {
                            holders.Add(new ReferenceHolder
                            {
                                Component = behaviour,
                                PropertyPath = iterator.propertyPath,
                                PointsToComponent = true
                            });
                        }
                        else if (value == oldGo)
                        {
                            holders.Add(new ReferenceHolder
                            {
                                Component = behaviour,
                                PropertyPath = iterator.propertyPath,
                                PointsToComponent = false
                            });
                        }
                    }
                }
            }

            return holders;
        }

        private static string ExtractLabel(GameObject buttonGo)
        {
            TextMeshProUGUI[] texts = buttonGo.GetComponentsInChildren<TextMeshProUGUI>(true);
            foreach (TextMeshProUGUI text in texts)
            {
                if (text.gameObject.name == "Label" && !string.IsNullOrWhiteSpace(text.text))
                {
                    return text.text;
                }
            }

            foreach (TextMeshProUGUI text in texts)
            {
                if (!string.IsNullOrWhiteSpace(text.text) &&
                    text.gameObject.name != "Subtitle")
                {
                    return text.text;
                }
            }

            return string.Empty;
        }

        private static void SetLabel(GameObject buttonGo, string label)
        {
            if (string.IsNullOrEmpty(label))
            {
                return;
            }

            TextMeshProUGUI[] texts = buttonGo.GetComponentsInChildren<TextMeshProUGUI>(true);
            foreach (TextMeshProUGUI text in texts)
            {
                if (text.gameObject.name == "Label")
                {
                    text.text = label;
                    EditorUtility.SetDirty(text);
                    return;
                }
            }
        }

        private static GameObject FindInScene(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Transform match = FindChild(root.transform, name);
                if (match != null)
                {
                    return match.gameObject;
                }
            }

            return null;
        }

        private static Transform FindChild(Transform root, string name)
        {
            if (root.name == name)
            {
                return root;
            }

            foreach (Transform child in root)
            {
                Transform match = FindChild(child, name);
                if (match != null)
                {
                    return match;
                }
            }

            return null;
        }
    }
}
#endif
