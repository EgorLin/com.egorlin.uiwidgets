using System;
using System.IO;
using EgorLin.UIWidgets.Core;
using EgorLin.UIWidgets.Core.Layouts;
using UnityEditor;
using UnityEngine;

namespace EgorLin.UIWidgets.Editor
{
    [CreateAssetMenu(menuName = "UIWidgets/Project Profile", fileName = "UIWidgetsProjectProfile")]
    public sealed class UIWidgetsProjectProfile : ScriptableObject
    {
        [Header("Core Assets")]
        public WindowSystemConfig DefaultConfig;
        public WindowCatalogConfig DefaultCatalog;
        public UILayoutPreferences DefaultLayoutPreferences;

        [Header("Root Paths & Namespace")]
        public string ScriptsRoot = "Assets/App/Scripts/Features/UI";
        public string PrefabsRoot = "Assets/App/Content/UI";
        public string FlowRoot = "Assets/App/Scripts/Features/Flow/UI";
        public string RootNamespace = "App.Scripts.Features.UI";

        [Header("Path Templates")]
        public string ScreenPathTemplate = "{ScriptsRoot}/{Feature}/{Variant}/Screens";
        public string ComponentPathTemplate = "{ScriptsRoot}/{Feature}/{Variant}/Components";
        public string FlowControllerPathTemplate = "{FlowRoot}/{Feature}/{Variant}/Controllers";
        public string ScreenPrefabPathTemplate = "{PrefabsRoot}/{Feature}/{Variant}/Screens";
        public string LayoutPrefabPathTemplate = "{PrefabsRoot}/{Feature}/{Variant}/Layouts";
        public string ComponentPrefabPathTemplate = "{PrefabsRoot}/{Feature}/{Variant}/Components";

        [Header("Naming Templates")]
        public string ScreenNameTemplate = "Screen{Feature}{Suffix}";
        public string LayoutNameTemplate = "Layout{Feature}{Suffix}";
        public string ComponentNameTemplate = "Component{Feature}{Suffix}";
        public string ControllerNameTemplate = "ControllerUI{Feature}{Suffix}";

        [Header("Hierarchy UX")]
        public bool ShowHierarchyBadges = true;

        private static UIWidgetsProjectProfile _cachedProfile;
        private static bool _searched;

        public static UIWidgetsProjectProfile FindActiveProfile()
        {
            if (_searched)
            {
                return _cachedProfile;
            }

            _searched = true;
            var guids = AssetDatabase.FindAssets("t:UIWidgetsProjectProfile");
            if (guids != null && guids.Length > 0)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[0]);
                _cachedProfile = AssetDatabase.LoadAssetAtPath<UIWidgetsProjectProfile>(path);
            }
            else
            {
                _cachedProfile = null;
            }

            return _cachedProfile;
        }

        public static void InvalidateCache()
        {
            _cachedProfile = null;
            _searched = false;
        }

        public static UIWidgetsProjectProfile CreateDefaultProfileAsset(string path = "Assets/Settings/UIWidgetsProjectProfile.asset")
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var profile = CreateInstance<UIWidgetsProjectProfile>();
            AssetDatabase.CreateAsset(profile, path);
            AssetDatabase.SaveAssets();
            _cachedProfile = profile;
            _searched = true;
            return profile;
        }

        private sealed class ProfileCacheInvalidator : AssetPostprocessor
        {
            private static void OnPostprocessAllAssets(
                string[] importedAssets,
                string[] deletedAssets,
                string[] movedAssets,
                string[] movedFromAssetPaths)
            {
                if (HasAssetExtension(importedAssets)
                    || HasAssetExtension(deletedAssets)
                    || HasAssetExtension(movedAssets)
                    || HasAssetExtension(movedFromAssetPaths))
                {
                    InvalidateCache();
                }
            }

            private static bool HasAssetExtension(string[] paths)
            {
                if (paths == null)
                {
                    return false;
                }

                for (var i = 0; i < paths.Length; i++)
                {
                    if (paths[i] != null && paths[i].EndsWith(".asset", StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }

                return false;
            }
        }
    }
}
