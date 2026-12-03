using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using EgorLin.UIWidgets.Core;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.UI;

namespace EgorLin.UIWidgets.Components
{
    public enum ScrollDirection : byte
    {
        Vertical = 0,
        Horizontal = 1
    }

    public class VirtualizedListWidget<TItem> : UIWidget where TItem : UIWidget
    {
        [SerializeField] private ScrollRect _scrollRect;
        [SerializeField] private AssetRef<TItem> _itemPrefab;
        [SerializeField] private ScrollDirection _direction = ScrollDirection.Vertical;
        [SerializeField] private float _defaultItemSize = 100f;
        [SerializeField] private float _spacing;
        [SerializeField] private float _paddingStart;
        [SerializeField] private float _paddingEnd;
        [SerializeField] private int _bufferCount = 1;

        private readonly Dictionary<int, TItem> _visibleItems = new Dictionary<int, TItem>();

        private float[] _offsets = Array.Empty<float>();
        private float[] _sizes = Array.Empty<float>();
        private int _itemCount;
        private Action<TItem, int> _bindCallback;
        private ComponentPool _fallbackPool;
        private IWindowPool _overridePool;
        private bool _hooked;

        public int ItemCount => _itemCount;
        public int VisibleItemCount => _visibleItems.Count;

        public bool TryGetVisibleItem(int index, out TItem item) => _visibleItems.TryGetValue(index, out item);

        private IWindowPool ActivePool => _overridePool ?? Pool ?? (_fallbackPool ??= new ComponentPool(dontDestroyOnLoad: false));

        internal void ConfigureForTests(
            ScrollRect scrollRect,
            TItem itemPrefab,
            ScrollDirection direction = ScrollDirection.Vertical,
            float defaultItemSize = 100f,
            float spacing = 0f,
            int bufferCount = 1,
            IWindowPool pool = null)
        {
            _scrollRect = scrollRect;
            _itemPrefab = AssetRef<TItem>.FromDirect(itemPrefab);
            _direction = direction;
            _defaultItemSize = defaultItemSize;
            _spacing = spacing;
            _bufferCount = bufferCount;
            _overridePool = pool;
        }

        public static (int first, int last) ComputeVisibleRange(
            float[] offsets,
            float[] sizes,
            int count,
            float scrollOffset,
            float viewportSize,
            int bufferCount)
        {
            if (count <= 0 || offsets == null || sizes == null || offsets.Length < count || sizes.Length < count)
            {
                return (0, -1);
            }

            var viewStart = Mathf.Max(0f, scrollOffset);
            var viewEnd = viewStart + Mathf.Max(0f, viewportSize);

            var idx = Array.BinarySearch(offsets, 0, count, viewStart);
            var first = idx >= 0 ? idx : (~idx) - 1;
            if (first < 0)
            {
                first = 0;
            }

            while (first < count - 1 && offsets[first] + sizes[first] < viewStart)
            {
                first++;
            }

            var endIdx = Array.BinarySearch(offsets, first, count - first, viewEnd);
            var last = endIdx >= 0 ? endIdx : (~endIdx) - 1;
            if (last < first)
            {
                last = first;
            }

            first = Mathf.Max(0, first - Math.Max(0, bufferCount));
            last = Mathf.Min(count - 1, last + Math.Max(0, bufferCount));
            return (first, last);
        }

        public void SetItemCount(int count, Action<TItem, int> bind, Func<int, float> itemSizeProvider = null)
        {
            if (count < 0)
            {
                count = 0;
            }

            ClearVisibleItems();
            _itemCount = count;
            _bindCallback = bind;

            if (_offsets.Length < count)
            {
                _offsets = new float[count];
                _sizes = new float[count];
            }

            var cursor = _paddingStart;
            for (var i = 0; i < count; i++)
            {
                var itemSize = itemSizeProvider != null ? Mathf.Max(1f, itemSizeProvider(i)) : _defaultItemSize;
                _offsets[i] = cursor;
                _sizes[i] = itemSize;
                cursor += itemSize + (i < count - 1 ? _spacing : 0f);
            }

            var totalSize = count > 0 ? cursor + _paddingEnd : 0f;
            if (_scrollRect != null && _scrollRect.content != null)
            {
                var sizeDelta = _scrollRect.content.sizeDelta;
                if (_direction == ScrollDirection.Vertical)
                {
                    sizeDelta.y = totalSize;
                }
                else
                {
                    sizeDelta.x = totalSize;
                }

                _scrollRect.content.sizeDelta = sizeDelta;
            }

            EnsureScrollHooked();
            RefreshVisible();
        }

        public void RefreshVisible()
        {
            if (_scrollRect == null || _scrollRect.content == null || _itemPrefab.DirectRef == null)
            {
                return;
            }

            var viewport = _scrollRect.viewport != null
                ? _scrollRect.viewport
                : (RectTransform)_scrollRect.transform;
            var viewportRect = viewport.rect;
            var contentPos = _scrollRect.content.anchoredPosition;

            var scrollOffset = _direction == ScrollDirection.Vertical
                ? Mathf.Max(0f, contentPos.y)
                : Mathf.Max(0f, -contentPos.x);
            var viewportSize = _direction == ScrollDirection.Vertical
                ? viewportRect.height
                : viewportRect.width;

            var (first, last) = ComputeVisibleRange(_offsets, _sizes, _itemCount, scrollOffset, viewportSize, _bufferCount);

            var toRemove = ListPool<int>.Get();
            try
            {
                foreach (var kv in _visibleItems)
                {
                    if (kv.Key < first || kv.Key > last)
                    {
                        toRemove.Add(kv.Key);
                    }
                }

                for (var i = 0; i < toRemove.Count; i++)
                {
                    var idx = toRemove[i];
                    if (_visibleItems.Remove(idx, out var item) && item != null)
                    {
                        UnregisterSubWidget(item);
                        ActivePool.Return(item);
                    }
                }
            }
            finally
            {
                ListPool<int>.Release(toRemove);
            }

            if (last < first)
            {
                return;
            }

            var prefab = _itemPrefab.DirectRef;
            for (var i = first; i <= last; i++)
            {
                if (_visibleItems.ContainsKey(i))
                {
                    continue;
                }

                var item = ActivePool.Spawn(prefab, _scrollRect.content);
                item.InitializeAsync(Services, ResourceLoader, ActivePool, DeInitToken).Forget();
                RegisterSubWidget(item);
                PositionItem(item.RectTransform, i);
                _visibleItems.Add(i, item);
                _bindCallback?.Invoke(item, i);
            }
        }

        public void Clear()
        {
            ClearVisibleItems();
            _itemCount = 0;
            _bindCallback = null;
        }

        protected override void OnPoolReturn()
        {
            base.OnPoolReturn();
            Clear();
        }

        protected override void OnDeInit()
        {
            base.OnDeInit();

            if (_hooked && _scrollRect != null)
            {
                _scrollRect.onValueChanged.RemoveListener(HandleScrollChanged);
            }

            _hooked = false;

            if (_fallbackPool != null)
            {
                foreach (var kv in _visibleItems)
                {
                    if (kv.Value != null)
                    {
                        UnregisterSubWidget(kv.Value);
                    }
                }

                _visibleItems.Clear();
                _fallbackPool.Dispose();
                _fallbackPool = null;
            }
            else
            {
                var externalPool = _overridePool ?? Pool;
                var canReturnToPool = externalPool != null && this != null && gameObject.scene.isLoaded;
                foreach (var kv in _visibleItems)
                {
                    if (kv.Value != null)
                    {
                        UnregisterSubWidget(kv.Value);
                        if (canReturnToPool)
                        {
                            externalPool.Return(kv.Value);
                        }
                    }
                }

                _visibleItems.Clear();
            }

            _itemCount = 0;
            _bindCallback = null;
        }

        private void EnsureScrollHooked()
        {
            if (_hooked || _scrollRect == null)
            {
                return;
            }

            _scrollRect.onValueChanged.AddListener(HandleScrollChanged);
            _hooked = true;
        }

        private void HandleScrollChanged(Vector2 _)
        {
            RefreshVisible();
        }

        private void PositionItem(RectTransform rect, int index)
        {
            var offset = _offsets[index];
            var size = _sizes[index];

            if (_direction == ScrollDirection.Vertical)
            {
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(1f, 1f);
                rect.pivot = new Vector2(0.5f, 1f);
                rect.anchoredPosition = new Vector2(0f, -offset);
                rect.sizeDelta = new Vector2(0f, size);
            }
            else
            {
                rect.anchorMin = new Vector2(0f, 0f);
                rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 0.5f);
                rect.anchoredPosition = new Vector2(offset, 0f);
                rect.sizeDelta = new Vector2(size, 0f);
            }
        }

        private void ClearVisibleItems()
        {
            if (_visibleItems.Count == 0)
            {
                return;
            }

            foreach (var kv in _visibleItems)
            {
                if (kv.Value != null)
                {
                    UnregisterSubWidget(kv.Value);
                    ActivePool.Return(kv.Value);
                }
            }

            _visibleItems.Clear();
        }
    }

    public class VirtualizedListWidget : VirtualizedListWidget<UIWidget>
    {
    }
}
