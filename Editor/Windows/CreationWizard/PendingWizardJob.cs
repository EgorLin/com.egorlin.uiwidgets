using System;
using System.Collections.Generic;
using System.IO;
using EgorLin.UIWidgets.Core;
using EgorLin.UIWidgets.Core.Layouts;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace EgorLin.UIWidgets.Editor
{
    [Serializable]
    internal sealed class PendingWizardComponent
    {
        public string TypeName;
        public string PrefabPath;
        public string SlotName;
        public int SlotId;
    }

    [Serializable]
    internal sealed class PendingWizardJob
    {
        public bool IsLayoutScreen;
        public string ScreenTypeName;
        public string ScreenPrefabPath;
        public string LayoutPrefabPath;
        public string CatalogAssetPath;
        public string LayoutPreferencesAssetPath;
        public List<PendingWizardComponent> Components = new List<PendingWizardComponent>();
    }

    internal static class PendingWizardJobRunner
    {
        private const string JobFilePath = "Library/UIWidgets/pending_wizard_job.json";

        public static void SaveJob(PendingWizardJob job)
        {
            var dir = Path.GetDirectoryName(JobFilePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            File.WriteAllText(JobFilePath, JsonUtility.ToJson(job, prettyPrint: true));
        }

        [InitializeOnLoadMethod]
        private static void ProcessPendingJob()
        {
            if (!File.Exists(JobFilePath))
            {
                return;
            }

            var json = File.ReadAllText(JobFilePath);
            File.Delete(JobFilePath);

            if (string.IsNullOrEmpty(json))
            {
                return;
            }

            var job = JsonUtility.FromJson<PendingWizardJob>(json);
            if (job == null)
            {
                return;
            }

            EditorApplication.delayCall += () => ExecuteJob(job);
        }

        private static void ExecuteJob(PendingWizardJob job)
        {
            var spawnedWidgets = new List<(PendingWizardComponent info, UIWidget prefab)>();

            for (var i = 0; i < job.Components.Count; i++)
            {
                var compInfo = job.Components[i];
                var compType = FindTypeByName(compInfo.TypeName);
                if (compType == null)
                {
                    Debug.LogWarning($"[UIWidgets Wizard] Could not resolve component type '{compInfo.TypeName}'.");
                    continue;
                }

                EnsureDirectory(compInfo.PrefabPath);
                var go = new GameObject(Path.GetFileNameWithoutExtension(compInfo.PrefabPath), typeof(RectTransform));
                go.AddComponent(compType);
                var prefabGo = PrefabUtility.SaveAsPrefabAsset(go, compInfo.PrefabPath);
                UnityEngine.Object.DestroyImmediate(go);

                var widget = prefabGo != null ? prefabGo.GetComponent<UIWidget>() : null;
                if (widget != null)
                {
                    spawnedWidgets.Add((compInfo, widget));
                }
            }

            UILayout layoutPrefab = null;
            if (job.IsLayoutScreen && !string.IsNullOrEmpty(job.LayoutPrefabPath))
            {
                EnsureDirectory(job.LayoutPrefabPath);
                var layoutGo = new GameObject(
                    Path.GetFileNameWithoutExtension(job.LayoutPrefabPath),
                    typeof(RectTransform),
                    typeof(Canvas),
                    typeof(CanvasScaler),
                    typeof(GraphicRaycaster),
                    typeof(UILayout));

                var slots = new UILayoutSlot[spawnedWidgets.Count];
                for (var i = 0; i < spawnedWidgets.Count; i++)
                {
                    var slotGo = new GameObject($"Slot_{spawnedWidgets[i].info.SlotName}", typeof(RectTransform), typeof(UILayoutSlot));
                    slotGo.transform.SetParent(layoutGo.transform, false);
                    var slotRect = (RectTransform)slotGo.transform;
                    slotRect.anchorMin = Vector2.zero;
                    slotRect.anchorMax = Vector2.one;
                    slotRect.offsetMin = Vector2.zero;
                    slotRect.offsetMax = Vector2.zero;

                    var slot = slotGo.GetComponent<UILayoutSlot>();
                    var soSlot = new SerializedObject(slot);
                    soSlot.FindProperty("_slotId").intValue = spawnedWidgets[i].info.SlotId;
                    soSlot.FindProperty("_slotName").stringValue = spawnedWidgets[i].info.SlotName;
                    soSlot.ApplyModifiedPropertiesWithoutUndo();
                    slots[i] = slot;
                }

                var layoutComp = layoutGo.GetComponent<UILayout>();
                var soLayout = new SerializedObject(layoutComp);
                var slotsProp = soLayout.FindProperty("_slots");
                slotsProp.arraySize = slots.Length;
                for (var i = 0; i < slots.Length; i++)
                {
                    slotsProp.GetArrayElementAtIndex(i).objectReferenceValue = slots[i];
                }

                soLayout.ApplyModifiedPropertiesWithoutUndo();
                var savedLayoutGo = PrefabUtility.SaveAsPrefabAsset(layoutGo, job.LayoutPrefabPath);
                UnityEngine.Object.DestroyImmediate(layoutGo);
                layoutPrefab = savedLayoutGo != null ? savedLayoutGo.GetComponent<UILayout>() : null;
            }

            if (!string.IsNullOrEmpty(job.ScreenTypeName) && !string.IsNullOrEmpty(job.ScreenPrefabPath))
            {
                var screenType = FindTypeByName(job.ScreenTypeName);
                if (screenType == null)
                {
                    Debug.LogWarning($"[UIWidgets Wizard] Could not resolve screen type '{job.ScreenTypeName}'.");
                    return;
                }

                EnsureDirectory(job.ScreenPrefabPath);
                GameObject screenGo = job.IsLayoutScreen
                    ? new GameObject(Path.GetFileNameWithoutExtension(job.ScreenPrefabPath), typeof(RectTransform))
                    : new GameObject(Path.GetFileNameWithoutExtension(job.ScreenPrefabPath), typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));

                var screenComp = (UIScreen)screenGo.AddComponent(screenType);

                if (job.IsLayoutScreen && layoutPrefab != null)
                {
                    var soScreen = new SerializedObject(screenComp);
                    var layoutsProp = soScreen.FindProperty("_layouts");
                    layoutsProp.arraySize = 1;
                    var entryProp = layoutsProp.GetArrayElementAtIndex(0);
                    entryProp.FindPropertyRelative("Layout").FindPropertyRelative("_directRef").objectReferenceValue = layoutPrefab;

                    if (!string.IsNullOrEmpty(job.LayoutPreferencesAssetPath))
                    {
                        var prefs = AssetDatabase.LoadAssetAtPath<UILayoutPreferences>(job.LayoutPreferencesAssetPath);
                        entryProp.FindPropertyRelative("Preferences").objectReferenceValue = prefs;
                    }

                    var bindingsProp = entryProp.FindPropertyRelative("Bindings");
                    bindingsProp.arraySize = spawnedWidgets.Count;
                    for (var i = 0; i < spawnedWidgets.Count; i++)
                    {
                        var bProp = bindingsProp.GetArrayElementAtIndex(i);
                        bProp.FindPropertyRelative("SlotId").intValue = spawnedWidgets[i].info.SlotId;
                        bProp.FindPropertyRelative("SlotName").stringValue = spawnedWidgets[i].info.SlotName;
                        bProp.FindPropertyRelative("Widget").FindPropertyRelative("_directRef").objectReferenceValue = spawnedWidgets[i].prefab;
                    }

                    soScreen.ApplyModifiedPropertiesWithoutUndo();
                }

                var savedScreenGo = PrefabUtility.SaveAsPrefabAsset(screenGo, job.ScreenPrefabPath);
                UnityEngine.Object.DestroyImmediate(screenGo);
                var savedScreen = savedScreenGo != null ? savedScreenGo.GetComponent<UIScreen>() : null;

                if (savedScreen != null && !string.IsNullOrEmpty(job.CatalogAssetPath))
                {
                    var catalog = AssetDatabase.LoadAssetAtPath<WindowCatalogConfig>(job.CatalogAssetPath);
                    if (catalog != null)
                    {
                        var soCat = new SerializedObject(catalog);
                        var entriesProp = soCat.FindProperty("_entries");
                        var idx = entriesProp.arraySize;
                        entriesProp.InsertArrayElementAtIndex(idx);
                        var newEntry = entriesProp.GetArrayElementAtIndex(idx);
                        newEntry.FindPropertyRelative("Screen").FindPropertyRelative("_directRef").objectReferenceValue = savedScreen;
                        newEntry.FindPropertyRelative("AssemblyQualifiedTypeName").stringValue = savedScreen.GetType().AssemblyQualifiedName;
                        soCat.ApplyModifiedPropertiesWithoutUndo();
                        catalog.InvalidateCache();
                        EditorUtility.SetDirty(catalog);
                    }
                }

                if (savedScreenGo != null)
                {
                    Selection.activeObject = savedScreenGo;
                    EditorGUIUtility.PingObject(savedScreenGo);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static Type FindTypeByName(string fullName)
        {
            var types = TypeCache.GetTypesDerivedFrom<UIWidget>();
            for (var i = 0; i < types.Count; i++)
            {
                if (types[i].FullName == fullName || types[i].Name == fullName)
                {
                    return types[i];
                }
            }

            return null;
        }

        private static void EnsureDirectory(string assetPath)
        {
            var dir = Path.GetDirectoryName(assetPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
        }
    }
}
