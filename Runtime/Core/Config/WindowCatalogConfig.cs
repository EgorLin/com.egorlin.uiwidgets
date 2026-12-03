using System;
using System.Collections.Generic;
using UnityEngine;

namespace EgorLin.UIWidgets.Core
{
    [Serializable]
    public struct ScreenCatalogEntry
    {
        public AssetRef<UIScreen> Screen;
        public string AssemblyQualifiedTypeName;
    }

    [CreateAssetMenu(menuName = "UIWidgets/Window Catalog", fileName = "WindowCatalog")]
    public class WindowCatalogConfig : ScriptableObject, IWindowCatalog
    {
        [SerializeField] private List<ScreenCatalogEntry> _entries = new List<ScreenCatalogEntry>();

        private Dictionary<Type, AssetRef<UIScreen>> _lookup;
        private List<AssetRef<UIScreen>> _allScreens;

        public IReadOnlyList<AssetRef<UIScreen>> AllScreens
        {
            get
            {
                EnsureCache();
                return _allScreens;
            }
        }

        public bool TryGetScreenRef<TScreen>(out AssetRef<UIScreen> assetRef) where TScreen : UIScreen
        {
            return TryGetScreenRef(typeof(TScreen), out assetRef);
        }

        public bool TryGetScreenRef(Type screenType, out AssetRef<UIScreen> assetRef)
        {
            if (screenType == null)
            {
                assetRef = default;
                return false;
            }

            EnsureCache();
            return _lookup.TryGetValue(screenType, out assetRef);
        }

        public void InvalidateCache()
        {
            _lookup = null;
            _allScreens = null;
        }

        private void EnsureCache()
        {
            if (_lookup != null)
            {
                return;
            }

            _lookup = new Dictionary<Type, AssetRef<UIScreen>>(_entries.Count);
            _allScreens = new List<AssetRef<UIScreen>>(_entries.Count);

            for (var i = 0; i < _entries.Count; i++)
            {
                var entry = _entries[i];
                if (entry.Screen.IsEmpty)
                {
                    continue;
                }

                Type screenType = null;
                if (entry.Screen.IsDirect)
                {
                    screenType = entry.Screen.DirectRef.GetType();
                }
                else if (!string.IsNullOrEmpty(entry.AssemblyQualifiedTypeName))
                {
                    screenType = Type.GetType(entry.AssemblyQualifiedTypeName, throwOnError: false);
                }

                if (screenType != null && !_lookup.ContainsKey(screenType))
                {
                    _lookup.Add(screenType, entry.Screen);
                    _allScreens.Add(entry.Screen);
                }
            }
        }
    }
}
