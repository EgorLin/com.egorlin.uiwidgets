using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using EgorLin.UIWidgets.Core;
using UnityEngine.Pool;

namespace EgorLin.UIWidgets.Components
{
    internal interface IKeyedListSource<TItem> where TItem : UIWidget
    {
        TItem Add();
        UniTask<TItem> AddAsync(CancellationToken ct);
        bool Remove(TItem item);
        UniTask<bool> RemoveAsync(TItem item, CancellationToken ct);
        void Clear();
        UniTask ClearAsync(CancellationToken ct);
    }

    public sealed class KeyedList<TKey, TItem> : IDisposable
        where TKey : IEquatable<TKey>
        where TItem : UIWidget
    {
        private readonly IKeyedListSource<TItem> _source;
        private readonly Dictionary<TKey, TItem> _map = new Dictionary<TKey, TItem>();

        public int Count => _map.Count;
        public IReadOnlyCollection<TItem> ActiveItems => _map.Values;

        public KeyedList(ListWidget<TItem> list)
        {
            _source = list ?? throw new ArgumentNullException(nameof(list));
        }

        internal KeyedList(IKeyedListSource<TItem> source)
        {
            _source = source ?? throw new ArgumentNullException(nameof(source));
        }

        public bool TryGet(TKey key, out TItem item)
        {
            return _map.TryGetValue(key, out item) && item != null;
        }

        public bool Contains(TKey key)
        {
            return _map.TryGetValue(key, out var item) && item != null;
        }

        public TItem Add(TKey key)
        {
            if (_map.ContainsKey(key))
            {
                throw new ArgumentException($"Key '{key}' already exists in {nameof(KeyedList<TKey, TItem>)}.", nameof(key));
            }

            var item = _source.Add();
            _map.Add(key, item);
            return item;
        }

        public async UniTask<TItem> AddAsync(TKey key, CancellationToken ct = default)
        {
            if (_map.ContainsKey(key))
            {
                throw new ArgumentException($"Key '{key}' already exists in {nameof(KeyedList<TKey, TItem>)}.", nameof(key));
            }

            var item = await _source.AddAsync(ct);
            if (item == null)
            {
                return null;
            }

            if (_map.ContainsKey(key))
            {
                _source.Remove(item);
                throw new InvalidOperationException($"Key '{key}' was added concurrently while awaiting AddAsync.");
            }

            _map.Add(key, item);
            return item;
        }

        public TItem GetOrAdd(TKey key, out bool created)
        {
            if (_map.TryGetValue(key, out var existing) && existing != null)
            {
                created = false;
                return existing;
            }

            var item = _source.Add();
            _map[key] = item;
            created = true;
            return item;
        }

        public bool Update<TState>(TKey key, in TState state, Action<TItem, TState> action)
        {
            if (!_map.TryGetValue(key, out var item) || item == null)
            {
                return false;
            }

            action?.Invoke(item, state);
            return true;
        }

        public bool Remove(TKey key)
        {
            if (!_map.Remove(key, out var item))
            {
                return false;
            }

            return _source.Remove(item);
        }

        public async UniTask<bool> RemoveAsync(TKey key, CancellationToken ct = default)
        {
            if (!_map.Remove(key, out var item))
            {
                return false;
            }

            return await _source.RemoveAsync(item, ct);
        }

        public void Sync<TData>(
            IReadOnlyList<TData> data,
            Func<TData, TKey> keySelector,
            Action<TItem, TData> onCreate,
            Action<TItem, TData> onUpdate,
            bool animateRemove = false,
            CancellationToken ct = default)
        {
            if (keySelector == null)
            {
                throw new ArgumentNullException(nameof(keySelector));
            }

            var expectedKeys = HashSetPool<TKey>.Get();
            var toRemove = ListPool<TKey>.Get();
            try
            {
                if (data != null)
                {
                    for (var i = 0; i < data.Count; i++)
                    {
                        var entry = data[i];
                        var key = keySelector(entry);
                        expectedKeys.Add(key);

                        var item = GetOrAdd(key, out var created);
                        if (created)
                        {
                            onCreate?.Invoke(item, entry);
                        }
                        else
                        {
                            onUpdate?.Invoke(item, entry);
                        }
                    }
                }

                foreach (var kv in _map)
                {
                    if (!expectedKeys.Contains(kv.Key))
                    {
                        toRemove.Add(kv.Key);
                    }
                }

                for (var i = 0; i < toRemove.Count; i++)
                {
                    if (animateRemove)
                    {
                        RemoveAsync(toRemove[i], ct).Forget();
                    }
                    else
                    {
                        Remove(toRemove[i]);
                    }
                }
            }
            finally
            {
                ListPool<TKey>.Release(toRemove);
                HashSetPool<TKey>.Release(expectedKeys);
            }
        }

        public void Clear()
        {
            _map.Clear();
            _source.Clear();
        }

        public async UniTask ClearAsync(CancellationToken ct = default)
        {
            _map.Clear();
            await _source.ClearAsync(ct);
        }

        public void Dispose()
        {
            _map.Clear();
        }
    }
}
