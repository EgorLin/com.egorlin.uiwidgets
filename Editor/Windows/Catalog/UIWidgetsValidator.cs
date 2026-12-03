using System.Collections.Generic;
using System.Reflection;
using EgorLin.UIWidgets.Core;
using EgorLin.UIWidgets.Core.Attributes;
using EgorLin.UIWidgets.Core.Layouts;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace EgorLin.UIWidgets.Editor
{
    public enum ValidationSeverity : byte
    {
        Info = 0,
        Warning = 1,
        Error = 2
    }

    public readonly struct ValidationIssue
    {
        public readonly ValidationSeverity Severity;
        public readonly string AssetPath;
        public readonly string ObjectName;
        public readonly string Message;
        public readonly UnityEngine.Object TargetObject;

        public ValidationIssue(
            ValidationSeverity severity,
            string assetPath,
            string objectName,
            string message,
            UnityEngine.Object targetObject = null)
        {
            Severity = severity;
            AssetPath = assetPath;
            ObjectName = objectName;
            Message = message;
            TargetObject = targetObject;
        }
    }

    public static class UIWidgetsValidator
    {
        public static List<ValidationIssue> ValidateProject(WindowCatalogConfig catalog, string prefabsRoot)
        {
            var issues = new List<ValidationIssue>();
            var registeredScreens = new HashSet<GameObject>();

            if (catalog != null)
            {
                var all = catalog.AllScreens;
                for (var i = 0; i < all.Count; i++)
                {
                    var screenRef = all[i];
                    if (screenRef.IsEmpty)
                    {
                        issues.Add(new ValidationIssue(
                            ValidationSeverity.Error,
                            AssetDatabase.GetAssetPath(catalog),
                            catalog.name,
                            $"Catalog entry #{i} is empty.",
                            catalog));
                        continue;
                    }

                    if (screenRef.IsDirect && screenRef.DirectRef != null)
                    {
                        registeredScreens.Add(screenRef.DirectRef.gameObject);
                    }
                }
            }

            var searchFolders = !string.IsNullOrEmpty(prefabsRoot) && AssetDatabase.IsValidFolder(prefabsRoot)
                ? new[] { prefabsRoot }
                : new[] { "Assets" };

            var guids = AssetDatabase.FindAssets("t:Prefab", searchFolders);
            for (var i = 0; i < guids.Length; i++)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    continue;
                }

                ValidateGameObjectHierarchy(prefab, path, issues);

                if (catalog != null && prefab.TryGetComponent<UIScreen>(out _) && !registeredScreens.Contains(prefab))
                {
                    issues.Add(new ValidationIssue(
                        ValidationSeverity.Warning,
                        path,
                        prefab.name,
                        "UIScreen prefab is not registered in the active WindowCatalogConfig.",
                        prefab));
                }
            }

            return issues;
        }

        public static void ValidateGameObjectHierarchy(GameObject root, string assetPath, List<ValidationIssue> issues)
        {
            if (root == null)
            {
                return;
            }

            var widgets = root.GetComponentsInChildren<UIWidget>(true);
            for (var i = 0; i < widgets.Length; i++)
            {
                var widget = widgets[i];
                if (widget == null)
                {
                    continue;
                }

                CheckRequiredReferences(widget, assetPath, issues);
            }

            var legacyTexts = root.GetComponentsInChildren<Text>(true);
            for (var i = 0; i < legacyTexts.Length; i++)
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Warning,
                    assetPath,
                    legacyTexts[i].gameObject.name,
                    "Legacy UnityEngine.UI.Text detected. Migrate to TMP_Text / TextWidget.",
                    legacyTexts[i].gameObject));
            }

            var legacyInputs = root.GetComponentsInChildren<InputField>(true);
            for (var i = 0; i < legacyInputs.Length; i++)
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Warning,
                    assetPath,
                    legacyInputs[i].gameObject.name,
                    "Legacy UnityEngine.UI.InputField detected. Migrate to TMP_InputField / InputFieldWidget.",
                    legacyInputs[i].gameObject));
            }

            var layouts = root.GetComponentsInChildren<UILayout>(true);
            for (var i = 0; i < layouts.Length; i++)
            {
                ValidateLayoutSlots(layouts[i], assetPath, issues);
            }
        }

        private static void CheckRequiredReferences(UIWidget widget, string assetPath, List<ValidationIssue> issues)
        {
            var type = widget.GetType();
            while (type != null && type != typeof(MonoBehaviour))
            {
                var fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                for (var i = 0; i < fields.Length; i++)
                {
                    var field = fields[i];
                    if (field.GetCustomAttribute<RequiredReferenceAttribute>() == null)
                    {
                        continue;
                    }

                    var val = field.GetValue(widget) as UnityEngine.Object;
                    if (val == null)
                    {
                        issues.Add(new ValidationIssue(
                            ValidationSeverity.Error,
                            assetPath,
                            widget.gameObject.name,
                            $"Missing [RequiredReference] '{field.Name}' on {widget.GetType().Name}.",
                            widget.gameObject));
                    }
                }

                type = type.BaseType;
            }
        }

        private static void ValidateLayoutSlots(UILayout layout, string assetPath, List<ValidationIssue> issues)
        {
            var slots = layout.GetComponentsInChildren<UILayoutSlot>(true);
            var seenIds = new HashSet<int>();

            for (var i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                if (slot.SlotId == 0 && string.IsNullOrEmpty(slot.SlotName))
                {
                    issues.Add(new ValidationIssue(
                        ValidationSeverity.Warning,
                        assetPath,
                        slot.gameObject.name,
                        "UILayoutSlot has both SlotId == 0 and empty SlotName.",
                        slot.gameObject));
                }

                if (slot.SlotId != 0 && !seenIds.Add(slot.SlotId))
                {
                    issues.Add(new ValidationIssue(
                        ValidationSeverity.Error,
                        assetPath,
                        slot.gameObject.name,
                        $"Duplicate UILayoutSlot SlotId {slot.SlotId} in '{layout.name}'.",
                        slot.gameObject));
                }
            }
        }
    }
}
