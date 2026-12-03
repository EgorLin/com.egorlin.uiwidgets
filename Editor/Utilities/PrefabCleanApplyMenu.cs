using System.Collections.Generic;
using EgorLin.UIWidgets.Core;
using EgorLin.UIWidgets.Core.Layouts;
using UnityEditor;
using UnityEngine;

namespace EgorLin.UIWidgets.Editor
{
    internal static class PrefabCleanApplyMenu
    {
        [MenuItem("GameObject/UIWidgets/Apply Layout Prefab Clean", false, 40)]
        private static void ApplyLayoutPrefabClean()
        {
            var go = Selection.activeGameObject;
            if (go == null)
            {
                return;
            }

            var prefabRoot = PrefabUtility.GetOutermostPrefabInstanceRoot(go);
            if (prefabRoot == null)
            {
                return;
            }

            var layout = prefabRoot.GetComponentInChildren<UILayout>(true);
            if (layout == null)
            {
                return;
            }

            var detached = new List<(Transform child, Transform parent, int siblingIndex)>();
            var slots = layout.GetComponentsInChildren<UILayoutSlot>(true);
            for (var i = 0; i < slots.Length; i++)
            {
                var container = slots[i].Container;
                for (var c = container.childCount - 1; c >= 0; c--)
                {
                    var child = container.GetChild(c);
                    if (child.TryGetComponent<UIWidget>(out _))
                    {
                        detached.Add((child, container, c));
                        child.SetParent(null, true);
                    }
                }
            }

            try
            {
                PrefabUtility.ApplyPrefabInstance(prefabRoot, InteractionMode.UserAction);
            }
            finally
            {
                for (var i = detached.Count - 1; i >= 0; i--)
                {
                    var entry = detached[i];
                    if (entry.child != null && entry.parent != null)
                    {
                        entry.child.SetParent(entry.parent, true);
                        entry.child.SetSiblingIndex(entry.siblingIndex);
                    }
                }
            }
        }

        [MenuItem("GameObject/UIWidgets/Apply Layout Prefab Clean", true)]
        private static bool ValidateApplyLayoutPrefabClean()
        {
            var go = Selection.activeGameObject;
            if (go == null)
            {
                return false;
            }

            var root = PrefabUtility.GetOutermostPrefabInstanceRoot(go);
            return root != null && root.GetComponentInChildren<UILayout>(true) != null;
        }
    }
}
