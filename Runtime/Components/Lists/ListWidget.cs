using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using EgorLin.UIWidgets.Core;
using UnityEngine;
using UnityEngine.Pool;

namespace EgorLin.UIWidgets.Components
{
    public class ListWidget<TItem> : UIWidget, IKeyedListSource<TItem> where TItem : UIWidget
    {
        [SerializeField] private AssetRef<TItem> _itemPrefab;
        [SerializeField] private Transform _container;

        private readonly List<TItem> _items = new List<TItem>();
        private readonly HashSet<TItem> _removingSet = new HashSet<TItem>();

        private ResourceHandle<TItem> _prefabHandle;
        private bool _hasPrefabHandle;
        private ComponentPool _fallbackPool;
        private IWindowPool _overridePool;
        private IResourceLoader _overrideLoader;
        private IWidgetServiceProvider _overrideServices;
        private CancellationTokenSource _setItemsCts;

        public IReadOnlyList<TItem> Items => _items;
        public int Count => _items.Count;

        public event Action<TItem> ItemAdded;
        public event Action<TItem> ItemRemoving;
        public event Action<TItem> ItemRemoved;

        protected Transform Container => _container != null ? _container : RectTransform;
        private IWindowPool ActivePool => _overridePool ?? Pool ?? (_fallbackPool ??= new ComponentPool(dontDestroyOnLoad: false));
        private IResourceLoader ActiveLoader => _overrideLoader ?? ResourceLoader;
        private IWidgetServiceProvider ActiveServices => _overrideServices ?? Services;

        internal void ConfigureForTests(
            TItem itemPrefab,
            Transform container = null,
            IWindowPool pool = null,
            IResourceLoader loader = null,
            IWidgetServiceProvider services = null)
        {
            _itemPrefab = AssetRef<TItem>.FromDirect(itemPrefab);
            _container = container;
            _overridePool = pool;
            _overrideLoader = loader;
            _overrideServices = services;
            _hasPrefabHandle = false;
            _prefabHandle.Dispose();
            _prefabHandle = default;
        }

        public void Prewarm(int count)
        {
            if (count <= 0)
            {
                return;
            }

            var prefab = _itemPrefab.DirectRef;
            if (prefab == null)
            {
                throw new InvalidOperationException(
                    $"Cannot synchronously Prewarm '{name}' because item prefab is not a direct reference. Use PrewarmAsync instead.");
            }

            ActivePool.Prewarm(prefab, count);
        }

        public async UniTask PrewarmAsync(int count, CancellationToken ct = default)
        {
            if (count <= 0)
            {
                return;
            }

            var prefab = await ResolvePrefabAsync(ct);
            if (prefab != null)
            {
                ActivePool.Prewarm(prefab, count);
            }
        }

        public TItem Add()
        {
            var prefab = _itemPrefab.DirectRef;
            if (prefab == null)
            {
                throw new InvalidOperationException(
                    $"Cannot synchronously Add on '{name}' because item prefab is not a direct reference. Use AddAsync instead.");
            }

            var item = ActivePool.Spawn(prefab, Container);
            item.InitializeAsync(ActiveServices, ActiveLoader, ActivePool, DeInitToken).Forget();
            if (!item.HiddenByDefault && item.State == WidgetState.Initialized)
            {
                item.ShowAsync(immediate: true, DeInitToken).Forget();
            }
            RegisterSpawnedItem(item);
            return item;
        }

        public async UniTask<TItem> AddAsync(CancellationToken ct = default)
        {
            var prefab = await ResolvePrefabAsync(ct);
            if (prefab == null)
            {
                return null;
            }

            var item = ActivePool.Spawn(prefab, Container);
            try
            {
                await item.InitializeAsync(ActiveServices, ActiveLoader, ActivePool, ct);
                ct.ThrowIfCancellationRequested();
                if (!item.HiddenByDefault && item.State == WidgetState.Initialized)
                {
                    await item.ShowAsync(immediate: true, ct);
                    ct.ThrowIfCancellationRequested();
                }
                RegisterSpawnedItem(item);
                return item;
            }
            catch
            {
                ActivePool.Return(item);
                throw;
            }
        }

        public bool Remove(TItem item)
        {
            if (item == null || !_items.Remove(item))
            {
                return false;
            }

            UnregisterSubWidget(item);
            NotifyItemRemoved(item);
            ActivePool.Return(item);
            return true;
        }

        public bool RemoveAt(int index)
        {
            if (index < 0 || index >= _items.Count)
            {
                return false;
            }

            return Remove(_items[index]);
        }

        public async UniTask<bool> RemoveAsync(TItem item, CancellationToken ct = default)
        {
            if (item == null || !_items.Contains(item) || !_removingSet.Add(item))
            {
                return false;
            }

            NotifyItemRemoving(item);
            try
            {
                await item.HideAsync(false, ct);
            }
            finally
            {
                _removingSet.Remove(item);
                Remove(item);
            }

            return true;
        }

        public void SetItems<TData>(IReadOnlyList<TData> data, Action<TItem, TData, int> bind)
        {
            CancelSetItems();

            var targetCount = data != null ? data.Count : 0;

            for (var i = _items.Count - 1; i >= targetCount; i--)
            {
                RemoveAt(i);
            }

            while (_items.Count < targetCount)
            {
                Add();
            }

            if (bind != null && data != null)
            {
                for (var i = 0; i < targetCount; i++)
                {
                    bind.Invoke(_items[i], data[i], i);
                }
            }
        }

        public async UniTask SetItemsAsync<TData>(
            IReadOnlyList<TData> data,
            Action<TItem, TData, int> bind,
            CancellationToken ct = default)
        {
            CancelSetItems();
            _setItemsCts = ct.CanBeCanceled
                ? CancellationTokenSource.CreateLinkedTokenSource(ct, DeInitToken)
                : CancellationTokenSource.CreateLinkedTokenSource(DeInitToken);
            var token = _setItemsCts.Token;

            var targetCount = data != null ? data.Count : 0;

            for (var i = _items.Count - 1; i >= targetCount; i--)
            {
                RemoveAt(i);
            }

            while (_items.Count < targetCount)
            {
                token.ThrowIfCancellationRequested();
                await AddAsync(token);
            }

            if (token.IsCancellationRequested || data == null || bind == null)
            {
                return;
            }

            var count = Math.Min(targetCount, _items.Count);
            for (var i = 0; i < count; i++)
            {
                bind.Invoke(_items[i], data[i], i);
            }
        }

        public bool TryFind<TState>(in TState state, Func<TItem, TState, bool> match, out TItem item)
        {
            if (match != null)
            {
                for (var i = 0; i < _items.Count; i++)
                {
                    var candidate = _items[i];
                    if (candidate != null && match.Invoke(candidate, state))
                    {
                        item = candidate;
                        return true;
                    }
                }
            }

            item = null;
            return false;
        }

        public void Clear()
        {
            CancelSetItems();
            _removingSet.Clear();

            for (var i = _items.Count - 1; i >= 0; i--)
            {
                var item = _items[i];
                _items.RemoveAt(i);
                if (item != null)
                {
                    UnregisterSubWidget(item);
                    NotifyItemRemoved(item);
                    ActivePool.Return(item);
                }
            }

            NotifyListCleared();
        }

        public async UniTask ClearAsync(CancellationToken ct = default)
        {
            CancelSetItems();
            if (_items.Count == 0)
            {
                NotifyListCleared();
                return;
            }

            var snapshot = ListPool<TItem>.Get();
            var tasks = ListPool<UniTask>.Get();
            try
            {
                for (var i = 0; i < _items.Count; i++)
                {
                    snapshot.Add(_items[i]);
                }

                for (var i = 0; i < snapshot.Count; i++)
                {
                    tasks.Add(RemoveAsync(snapshot[i], ct));
                }

                await UniTask.WhenAll(tasks);
            }
            finally
            {
                ListPool<UniTask>.Release(tasks);
                ListPool<TItem>.Release(snapshot);
            }

            NotifyListCleared();
        }

        public KeyedList<TKey, TItem> AsKeyed<TKey>() where TKey : IEquatable<TKey>
        {
            return new KeyedList<TKey, TItem>(this);
        }

        protected override void OnPoolReturn()
        {
            base.OnPoolReturn();
            Clear();
        }

        protected override void OnDeInit()
        {
            base.OnDeInit();
            CancelSetItems();
            _removingSet.Clear();

            if (_fallbackPool != null)
            {
                for (var i = _items.Count - 1; i >= 0; i--)
                {
                    var item = _items[i];
                    _items.RemoveAt(i);
                    if (item != null)
                    {
                        UnregisterSubWidget(item);
                        NotifyItemRemoved(item);
                    }
                }

                _fallbackPool.Dispose();
                _fallbackPool = null;
            }
            else
            {
                var externalPool = _overridePool ?? Pool;
                var canReturnToPool = externalPool != null && this != null && gameObject.scene.isLoaded;
                for (var i = _items.Count - 1; i >= 0; i--)
                {
                    var item = _items[i];
                    _items.RemoveAt(i);
                    if (item != null)
                    {
                        UnregisterSubWidget(item);
                        NotifyItemRemoved(item);
                        if (canReturnToPool)
                        {
                            externalPool.Return(item);
                        }
                    }
                }
            }

            ItemAdded = null;
            ItemRemoving = null;
            ItemRemoved = null;

            if (_hasPrefabHandle)
            {
                _prefabHandle.Dispose();
                _prefabHandle = default;
                _hasPrefabHandle = false;
            }
        }

        private async UniTask<TItem> ResolvePrefabAsync(CancellationToken ct)
        {
            if (_itemPrefab.IsDirect)
            {
                return _itemPrefab.DirectRef;
            }

            if (_hasPrefabHandle && _prefabHandle.IsValid)
            {
                return _prefabHandle.Asset;
            }

            if (_itemPrefab.IsEmpty)
            {
                return null;
            }

            var loader = ActiveLoader ?? new DirectResourceLoader();
            var ownsLoader = ActiveLoader == null;
            try
            {
                var handle = await loader.LoadAsync(_itemPrefab, ct);
                if (!handle.IsValid)
                {
                    handle.Dispose();
                    return null;
                }

                if (_hasPrefabHandle)
                {
                    _prefabHandle.Dispose();
                }

                _prefabHandle = handle;
                _hasPrefabHandle = true;
                return handle.Asset;
            }
            finally
            {
                if (ownsLoader)
                {
                    loader.Dispose();
                }
            }
        }

        private void RegisterSpawnedItem(TItem item)
        {
            _items.Add(item);
            RegisterSubWidget(item);
            NotifyItemAdded(item);
        }

        private void CancelSetItems()
        {
            if (_setItemsCts == null)
            {
                return;
            }

            if (!_setItemsCts.IsCancellationRequested)
            {
                _setItemsCts.Cancel();
            }

            _setItemsCts.Dispose();
            _setItemsCts = null;
        }

        private void NotifyItemAdded(TItem item)
        {
            var modules = Modules;
            for (var i = 0; i < modules.Count; i++)
            {
                if (modules[i] is IListModule listModule)
                {
                    listModule.OnItemAdded(item);
                }
            }

            ItemAdded?.Invoke(item);
        }

        private void NotifyItemRemoving(TItem item)
        {
            var modules = Modules;
            for (var i = 0; i < modules.Count; i++)
            {
                if (modules[i] is IListModule listModule)
                {
                    listModule.OnItemRemoving(item);
                }
            }

            ItemRemoving?.Invoke(item);
        }

        private void NotifyItemRemoved(TItem item)
        {
            var modules = Modules;
            for (var i = 0; i < modules.Count; i++)
            {
                if (modules[i] is IListModule listModule)
                {
                    listModule.OnItemRemoved(item);
                }
            }

            ItemRemoved?.Invoke(item);
        }

        private void NotifyListCleared()
        {
            var modules = Modules;
            for (var i = 0; i < modules.Count; i++)
            {
                if (modules[i] is IListModule listModule)
                {
                    listModule.OnListCleared();
                }
            }
        }
    }

    public class ListWidget : ListWidget<UIWidget>
    {
        private sealed class TypedListAdapter<TItem> : IKeyedListSource<TItem> where TItem : UIWidget
        {
            private readonly ListWidget _list;

            public TypedListAdapter(ListWidget list)
            {
                _list = list;
            }

            public TItem Add() => (TItem)_list.Add();

            public async UniTask<TItem> AddAsync(CancellationToken ct)
            {
                var item = await _list.AddAsync(ct);
                return (TItem)item;
            }

            public bool Remove(TItem item) => _list.Remove(item);
            public UniTask<bool> RemoveAsync(TItem item, CancellationToken ct) => _list.RemoveAsync(item, ct);
            public void Clear() => _list.Clear();
            public UniTask ClearAsync(CancellationToken ct) => _list.ClearAsync(ct);
        }

        public KeyedList<TKey, TItem> AsKeyed<TKey, TItem>()
            where TKey : IEquatable<TKey>
            where TItem : UIWidget
        {
            return new KeyedList<TKey, TItem>(new TypedListAdapter<TItem>(this));
        }
    }
}
