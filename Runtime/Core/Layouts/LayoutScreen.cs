using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Pool;

namespace EgorLin.UIWidgets.Core.Layouts
{
    public abstract class LayoutScreen : UIScreen
    {
        [Serializable]
        public struct SlotBinding
        {
            public int SlotId;
            public string SlotName;
            public AssetRef<UIWidget> Widget;
        }

        [Serializable]
        public struct LayoutEntry
        {
            public AssetRef<UILayout> Layout;
            public UILayoutPreferences Preferences;
            public LayoutTargetFilter TargetFilter;
            public SlotBinding[] Bindings;
        }

        private readonly struct BoundWidgetEntry
        {
            public readonly int SlotId;
            public readonly string SlotName;
            public readonly UIWidget Widget;

            public BoundWidgetEntry(int slotId, string slotName, UIWidget widget)
            {
                SlotId = slotId;
                SlotName = slotName;
                Widget = widget;
            }
        }

        [SerializeField] private LayoutEntry[] _layouts = Array.Empty<LayoutEntry>();

        private readonly List<BoundWidgetEntry> _boundWidgets = new List<BoundWidgetEntry>();
        private readonly List<IDisposable> _loadedHandles = new List<IDisposable>();
        private UILayout _activeLayout;

        public UILayout ActiveLayout => _activeLayout;

        public override Canvas Canvas => _activeLayout != null && _activeLayout.Canvas != null
            ? _activeLayout.Canvas
            : base.Canvas;

        internal void SetLayoutsForTests(params LayoutEntry[] layouts)
        {
            _layouts = layouts ?? Array.Empty<LayoutEntry>();
        }

        protected override async UniTask OnInitAsync(IWidgetServiceProvider services, CancellationToken ct)
        {
            if (_layouts == null || _layouts.Length == 0)
            {
                return;
            }

            var selector = services != null && services.TryResolve<ILayoutSelector>(out var customSelector)
                ? customSelector
                : DefaultLayoutSelector.Instance;

            var index = selector.SelectLayoutIndex(_layouts, LayoutQueryContext.Current);
            if (index < 0 || index >= _layouts.Length)
            {
                return;
            }

            var entry = _layouts[index];
            var loader = ResourceLoader ?? new DirectResourceLoader();
            var ownsLoader = ResourceLoader == null;

            try
            {
                if (!entry.Layout.IsEmpty)
                {
                    var layoutHandle = await loader.LoadAsync(entry.Layout, ct);
                    _loadedHandles.Add(layoutHandle);

                    if (layoutHandle.IsValid)
                    {
                        _activeLayout = SpawnWidget(layoutHandle.Asset, transform);
                        _activeLayout.SetFullRect();
                        _activeLayout.ApplyPreferences(entry.Preferences);
                        await _activeLayout.InitializeAsync(services, loader, Pool, ct);
                        RegisterSubWidget(_activeLayout);
                    }
                }

                var bindings = entry.Bindings;
                if (bindings == null || bindings.Length == 0)
                {
                    return;
                }

                var parentRoot = _activeLayout != null ? _activeLayout.RectTransform : RectTransform;
                var initTasks = ListPool<UniTask>.Get();
                try
                {
                    for (var i = 0; i < bindings.Length; i++)
                    {
                        var binding = bindings[i];
                        if (binding.Widget.IsEmpty)
                        {
                            continue;
                        }

                        var widgetHandle = await loader.LoadAsync(binding.Widget, ct);
                        _loadedHandles.Add(widgetHandle);
                        if (!widgetHandle.IsValid)
                        {
                            continue;
                        }

                        var slotTransform = parentRoot;
                        if (_activeLayout != null && _activeLayout.TryFindSlot(binding.SlotId, binding.SlotName, out var slot))
                        {
                            slotTransform = slot.Container;
                        }

                        var widget = SpawnWidget(widgetHandle.Asset, slotTransform);
                        _boundWidgets.Add(new BoundWidgetEntry(binding.SlotId, binding.SlotName, widget));
                        RegisterSubWidget(widget);
                        initTasks.Add(widget.InitializeAsync(services, loader, Pool, ct));
                    }

                    if (initTasks.Count > 0)
                    {
                        await UniTask.WhenAll(initTasks);
                    }
                }
                finally
                {
                    ListPool<UniTask>.Release(initTasks);
                }
            }
            finally
            {
                if (ownsLoader)
                {
                    loader.Dispose();
                }
            }
        }

        public bool TryGetSlot<T>(out T widget) where T : UIWidget
        {
            for (var i = 0; i < _boundWidgets.Count; i++)
            {
                if (_boundWidgets[i].Widget is T typed)
                {
                    widget = typed;
                    return true;
                }
            }

            widget = null;
            return false;
        }

        public bool TryGetSlot<T>(int slotId, out T widget) where T : UIWidget
        {
            for (var i = 0; i < _boundWidgets.Count; i++)
            {
                var entry = _boundWidgets[i];
                if (entry.SlotId == slotId && entry.Widget is T typed)
                {
                    widget = typed;
                    return true;
                }
            }

            widget = null;
            return false;
        }

        public bool TryGetSlot<T>(string slotName, out T widget) where T : UIWidget
        {
            if (string.IsNullOrEmpty(slotName))
            {
                widget = null;
                return false;
            }

            for (var i = 0; i < _boundWidgets.Count; i++)
            {
                var entry = _boundWidgets[i];
                if (string.Equals(entry.SlotName, slotName, StringComparison.Ordinal) && entry.Widget is T typed)
                {
                    widget = typed;
                    return true;
                }
            }

            widget = null;
            return false;
        }

        public T GetSlot<T>() where T : UIWidget
        {
            if (TryGetSlot<T>(out var widget))
            {
                return widget;
            }

            throw new KeyNotFoundException($"Slot widget of type '{typeof(T).Name}' was not found on '{name}'.");
        }

        public void GetSlots<T>(List<T> results) where T : UIWidget
        {
            if (results == null)
            {
                throw new ArgumentNullException(nameof(results));
            }

            for (var i = 0; i < _boundWidgets.Count; i++)
            {
                if (_boundWidgets[i].Widget is T typed)
                {
                    results.Add(typed);
                }
            }
        }

        protected override void OnDeInit()
        {
            base.OnDeInit();

            for (var i = _boundWidgets.Count - 1; i >= 0; i--)
            {
                var widget = _boundWidgets[i].Widget;
                if (widget != null)
                {
                    UnregisterSubWidget(widget);
                    DespawnWidget(widget);
                }
            }

            _boundWidgets.Clear();

            if (_activeLayout != null)
            {
                UnregisterSubWidget(_activeLayout);
                DespawnWidget(_activeLayout);
                _activeLayout = null;
            }

            for (var i = 0; i < _loadedHandles.Count; i++)
            {
                _loadedHandles[i]?.Dispose();
            }

            _loadedHandles.Clear();
        }

        private T SpawnWidget<T>(T prefab, Transform parent) where T : UIWidget
        {
            return Pool != null ? Pool.Spawn(prefab, parent) : UnityEngine.Object.Instantiate(prefab, parent);
        }

        private void DespawnWidget(UIWidget widget)
        {
            if (widget == null)
            {
                return;
            }

            if (Pool != null && this != null && gameObject.scene.isLoaded)
            {
                Pool.Return(widget);
            }
            else if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(widget.gameObject);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(widget.gameObject);
            }
        }
    }
}
