using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace EgorLin.UIWidgets.Core
{
    public interface IResourceLoader : IDisposable
    {
        UniTask<ResourceHandle<T>> LoadAsync<T>(AssetRef<T> assetRef, CancellationToken ct = default)
            where T : UnityEngine.Object;

        bool TryGetLoaded<T>(AssetRef<T> assetRef, out ResourceHandle<T> handle)
            where T : UnityEngine.Object;
    }
}
