using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace EgorLin.UIWidgets.Core
{
    public sealed class DirectResourceLoader : IResourceLoader
    {
        public UniTask<ResourceHandle<T>> LoadAsync<T>(AssetRef<T> assetRef, CancellationToken ct = default)
            where T : UnityEngine.Object
        {
            ct.ThrowIfCancellationRequested();

            if (assetRef.IsDirect)
            {
                return UniTask.FromResult(new ResourceHandle<T>(assetRef.DirectRef));
            }

            if (assetRef.IsEmpty)
            {
                return UniTask.FromResult(default(ResourceHandle<T>));
            }

            throw new InvalidOperationException(
                $"Cannot load addressable key '{assetRef.AddressableKey}' with {nameof(DirectResourceLoader)}. Register AddressablesResourceLoader instead.");
        }

        public bool TryGetLoaded<T>(AssetRef<T> assetRef, out ResourceHandle<T> handle)
            where T : UnityEngine.Object
        {
            if (assetRef.IsDirect)
            {
                handle = new ResourceHandle<T>(assetRef.DirectRef);
                return true;
            }

            handle = default;
            return false;
        }

        public void Dispose()
        {
        }
    }
}
