using System;
using System.Collections.Generic;

namespace EgorLin.UIWidgets.Core
{
    public interface IWindowCatalog
    {
        bool TryGetScreenRef<TScreen>(out AssetRef<UIScreen> assetRef) where TScreen : UIScreen;
        bool TryGetScreenRef(Type screenType, out AssetRef<UIScreen> assetRef);
        IReadOnlyList<AssetRef<UIScreen>> AllScreens { get; }
    }
}
