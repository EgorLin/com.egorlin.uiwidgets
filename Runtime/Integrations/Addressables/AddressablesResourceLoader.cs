#if UIWIDGETS_ADDRESSABLES
using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using EgorLin.UIWidgets.Core;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace EgorLin.UIWidgets.Addressables
{
    public sealed class AddressablesResourceLoader : IResourceLoader, IResourceReleaser
    {
        private sealed class LoadedEntry
        {
            public string Key;
            public AsyncOperationHandle<UnityEngine.Object> Handle;
            public UniTask<UnityEngine.Object> LoadTask;
            public UnityEngine.Object Asset;
            public int RefCount;
            public bool IsCompleted;
            public bool IsReleased;
        }

        private readonly Dictionary<string, LoadedEntry> _entries =
            new Dictionary<string, LoadedEntry>(StringComparer.Ordinal);
        private readonly Dictionary<int, LoadedEntry> _activeHandles = new Dictionary<int, LoadedEntry>();

        private int _nextHandleId = 1;
        private bool _disposed;

        public int ActiveHandleCount => _activeHandles.Count;
        public int CachedEntryCount => _entries.Count;

        public async UniTask<ResourceHandle<T>> LoadAsync<T>(AssetRef<T> assetRef, CancellationToken ct = default)
            where T : UnityEngine.Object
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(AddressablesResourceLoader));
            }

            ct.ThrowIfCancellationRequested();

            if (assetRef.IsDirect)
            {
                return new ResourceHandle<T>(assetRef.DirectRef);
            }

            if (assetRef.IsEmpty)
            {
                return default;
            }

            var key = assetRef.AddressableKey;
            if (!_entries.TryGetValue(key, out var entry))
            {
                var op = UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<UnityEngine.Object>(key);
                entry = new LoadedEntry
                {
                    Key = key,
                    Handle = op
                };
                _entries.Add(key, entry);
                entry.LoadTask = RunLoadAsync(entry, op);
            }

            var handleId = _nextHandleId++;
            entry.RefCount++;
            _activeHandles.Add(handleId, entry);

            try
            {
                if (ct.CanBeCanceled)
                {
                    await entry.LoadTask.AttachExternalCancellation(ct);
                }
                else
                {
                    await entry.LoadTask;
                }
            }
            catch
            {
                Release(handleId);
                throw;
            }

            var typed = ExtractAsset<T>(entry.Asset);
            if (typed == null)
            {
                Release(handleId);
                return default;
            }

            return new ResourceHandle<T>(typed, this, handleId);
        }

        public bool TryGetLoaded<T>(AssetRef<T> assetRef, out ResourceHandle<T> handle)
            where T : UnityEngine.Object
        {
            if (assetRef.IsDirect)
            {
                handle = new ResourceHandle<T>(assetRef.DirectRef);
                return true;
            }

            if (assetRef.IsAddressable
                && _entries.TryGetValue(assetRef.AddressableKey, out var entry)
                && entry.IsCompleted
                && !entry.IsReleased)
            {
                var typed = ExtractAsset<T>(entry.Asset);
                if (typed != null)
                {
                    var handleId = _nextHandleId++;
                    entry.RefCount++;
                    _activeHandles.Add(handleId, entry);
                    handle = new ResourceHandle<T>(typed, this, handleId);
                    return true;
                }
            }

            handle = default;
            return false;
        }

        public void Release(int handleId)
        {
            if (!_activeHandles.Remove(handleId, out var entry))
            {
                return;
            }

            entry.RefCount--;
            if (entry.RefCount <= 0 && entry.IsCompleted && !entry.IsReleased)
            {
                ReleaseEntry(entry);
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _activeHandles.Clear();

            foreach (var kv in _entries)
            {
                var entry = kv.Value;
                entry.RefCount = 0;
                if (entry.IsCompleted && !entry.IsReleased)
                {
                    entry.IsReleased = true;
                    if (entry.Handle.IsValid())
                    {
                        UnityEngine.AddressableAssets.Addressables.Release(entry.Handle);
                    }
                }
            }

            _entries.Clear();
        }

        private async UniTask<UnityEngine.Object> RunLoadAsync(
            LoadedEntry entry,
            AsyncOperationHandle<UnityEngine.Object> op)
        {
            try
            {
                var result = await op.ToUniTask();
                entry.Asset = op.Status == AsyncOperationStatus.Succeeded ? result : null;
                return entry.Asset;
            }
            catch
            {
                entry.Asset = null;
                throw;
            }
            finally
            {
                entry.IsCompleted = true;
                if (entry.RefCount <= 0 && !entry.IsReleased)
                {
                    ReleaseEntry(entry);
                }
            }
        }

        private void ReleaseEntry(LoadedEntry entry)
        {
            if (entry.IsReleased)
            {
                return;
            }

            entry.IsReleased = true;
            _entries.Remove(entry.Key);

            if (entry.Handle.IsValid())
            {
                UnityEngine.AddressableAssets.Addressables.Release(entry.Handle);
            }
        }

        private static T ExtractAsset<T>(UnityEngine.Object raw) where T : UnityEngine.Object
        {
            if (raw is T direct)
            {
                return direct;
            }

            if (typeof(Component).IsAssignableFrom(typeof(T)) && raw is GameObject go)
            {
                return go.GetComponent<T>();
            }

            return null;
        }
    }
}
#endif
