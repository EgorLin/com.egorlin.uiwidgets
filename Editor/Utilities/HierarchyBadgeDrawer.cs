using EgorLin.UIWidgets.Core;
using UnityEditor;
using UnityEngine;

namespace EgorLin.UIWidgets.Editor
{
    [InitializeOnLoad]
    internal static class HierarchyBadgeDrawer
    {
        static HierarchyBadgeDrawer()
        {
            EditorApplication.hierarchyWindowItemOnGUI += OnHierarchyItemGUI;
        }

        private static void OnHierarchyItemGUI(int instanceId, Rect selectionRect)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint)
            {
                return;
            }

            var profile = UIWidgetsProjectProfile.FindActiveProfile();
            if (profile != null && !profile.ShowHierarchyBadges)
            {
                return;
            }

            var obj = EditorUtility.EntityIdToObject(instanceId);
            if (!(obj is GameObject go))
            {
                return;
            }

            if (!go.TryGetComponent<UIWidget>(out var widget) || !widget.HiddenByDefault)
            {
                return;
            }

            var icon = UIWidgetsEditorIcons.HierarchyHiddenByDefault;
            if (icon == null)
            {
                return;
            }

            var iconRect = new Rect(selectionRect.xMax - 18f, selectionRect.y + 1f, 14f, 14f);
            GUI.DrawTexture(iconRect, icon, ScaleMode.ScaleToFit);
        }
    }
}
