using System;
using System.Collections.Generic;

namespace EgorLin.UIWidgets.Core
{
    public sealed class InMemoryWindowCatalog : IWindowCatalog
    {
        private readonly Dictionary<Type, AssetRef<UIScreen>> _lookup = new Dictionary<Type, AssetRef<UIScreen>>();
        private readonly List<AssetRef<UIScreen>> _allScreens = new List<AssetRef<UIScreen>>();

        public IReadOnlyList<AssetRef<UIScreen>> AllScreens => _allScreens;

        public InMemoryWindowCatalog Register<TScreen>(TScreen prefab) where TScreen : UIScreen
        {
            if (prefab == null)
            {
                throw new ArgumentNullException(nameof(prefab));
            }

            return Register(typeof(TScreen), AssetRef<UIScreen>.FromDirect(prefab));
        }

        public InMemoryWindowCatalog Register<TScreen>(AssetRef<UIScreen> assetRef) where TScreen : UIScreen
        {
            return Register(typeof(TScreen), assetRef);
        }

        public InMemoryWindowCatalog Register(Type screenType, AssetRef<UIScreen> assetRef)
        {
            if (screenType == null)
            {
                throw new ArgumentNullException(nameof(screenType));
            }

            if (assetRef.IsEmpty)
            {
                throw new ArgumentException("AssetRef cannot be empty.", nameof(assetRef));
            }

            if (!_lookup.ContainsKey(screenType))
            {
                _allScreens.Add(assetRef);
            }

            _lookup[screenType] = assetRef;
            return this;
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

            return _lookup.TryGetValue(screenType, out assetRef);
        }
    }
}
