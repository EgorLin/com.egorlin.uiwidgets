#if UIWIDGETS_ADDRESSABLES
using System;
using EgorLin.UIWidgets.Editor;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEngine;

namespace EgorLin.UIWidgets.Addressables.Editor
{
    [InitializeOnLoad]
    internal static class AddressablesEditorBridge
    {
        static AddressablesEditorBridge()
        {
            AssetRefAddressablesBridge.TryGetAddressableKey = GetAddressableKey;
            AssetRefAddressablesBridge.TryResolveEditorAsset = ResolveEditorAsset;
        }

        private static string GetAddressableKey(UnityEngine.Object obj)
        {
            if (obj == null)
            {
                return null;
            }

            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
            {
                return null;
            }

            var path = AssetDatabase.GetAssetPath(obj);
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            var guid = AssetDatabase.AssetPathToGUID(path);
            var entry = settings.FindAssetEntry(guid);
            return entry != null ? entry.address : null;
        }

        private static UnityEngine.Object ResolveEditorAsset(string key, Type expectedType)
        {
            if (string.IsNullOrEmpty(key))
            {
                return null;
            }

            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
            {
                return null;
            }

            foreach (var group in settings.groups)
            {
                if (group == null)
                {
                    continue;
                }

                foreach (var entry in group.entries)
                {
                    if (entry != null && string.Equals(entry.address, key, StringComparison.Ordinal))
                    {
                        return AssetDatabase.LoadAssetAtPath(entry.AssetPath, expectedType ?? typeof(UnityEngine.Object));
                    }
                }
            }

            return null;
        }
    }
}
#endif
