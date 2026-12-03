using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace EgorLin.UIWidgets.Editor
{
    internal static class UIWidgetsEditorIcons
    {
        private const string IconsRoot = "Packages/com.egorlin.uiwidgets/Editor/Assets/Icons/";
        private static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

        public static Texture2D Error => Load("error_icon.png");
        public static Texture2D Warning => Load("warning_icon.png");
        public static Texture2D HierarchyHiddenByDefault => Load("hierarchy_hbd.png");

        public static Texture2D Load(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath))
            {
                return null;
            }

            if (Cache.TryGetValue(relativePath, out var cached))
            {
                return cached;
            }

            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(IconsRoot + relativePath);
            Cache[relativePath] = texture;
            return texture;
        }
    }
}
