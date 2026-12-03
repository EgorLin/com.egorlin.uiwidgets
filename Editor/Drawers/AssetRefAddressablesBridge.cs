using System;

namespace EgorLin.UIWidgets.Editor
{
    public static class AssetRefAddressablesBridge
    {
        public static Func<UnityEngine.Object, string> TryGetAddressableKey;
        public static Func<string, Type, UnityEngine.Object> TryResolveEditorAsset;

        public static bool IsAvailable => TryGetAddressableKey != null;
    }
}
