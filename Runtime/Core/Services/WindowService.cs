using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using EgorLin.UIWidgets.Core.Layouts;
using UnityEngine;
using UnityEngine.Pool;

namespace EgorLin.UIWidgets.Core
{
    public sealed class WindowService : IWindowService
    {
        private readonly IWindowCatalog _catalog;
        private readonly WindowSystemConfig _config;
        private readonly IResourceLoader _resourceLoader;
        private readonly IWindowPool _pool;
        private readonly IWidgetServiceProvider _serviceProvider;
        private readonly ILayoutSelector _layoutSelector;
        private readonly Camera _uiCamera;
        private readonly Transform _uiRoot;

        private readonly bool _ownsConfig;
        private readonly bool _ownsLoader;
        private readonly bool _ownsPool;
        private readonly bool _ownsRoot;

        private readonly List<ScreenRecord> _activeRecords = new List<ScreenRecord>();
        private readonly List<UIScreen> _openedScreensView = new List<UIScreen>();
        private readonly List<IWindowLifecycleObserver> _observers = new List<IWindowLifecycleObserver>();

        private readonly WindowLayerCoordinator _layerCoordinator = new WindowLayerCoordinator();
        private readonly WindowFocusCoordinator _focusCoordinator = new WindowFocusCoordinator();

        private long _nextSequence = 1;
        private bool _disposed;

        public IReadOnlyList<UIScreen> OpenedScreens => _openedScreensView;

        public WindowService(
            IWindowCatalog catalog,
            WindowSystemConfig config = null,
            IResourceLoader resourceLoader = null,
            IWindowPool pool = null,
            IWidgetServiceProvider serviceProvider = null,
            ILayoutSelector layoutSelector = null,
            Transform uiRoot = null,
            Camera uiCamera = null)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _ownsConfig = config == null;
            _config = config != null ? config : WindowSystemConfig.CreateDefaultRuntime();

            _ownsLoader = resourceLoader == null;
            _resourceLoader = resourceLoader ?? new DirectResourceLoader();

            _ownsPool = pool == null;
            _pool = pool ?? new ComponentPool(dontDestroyOnLoad: _config.PersistAcrossScenes);

            _serviceProvider = serviceProvider ?? NullWidgetServiceProvider.Instance;
            _layoutSelector = layoutSelector ?? DefaultLayoutSelector.Instance;
            _uiCamera = uiCamera;

            if (uiRoot != null)
            {
                _uiRoot = uiRoot;
            }
            else
            {
                var rootGo = new GameObject("[UIWidgets Root]");
                if (_config.PersistAcrossScenes && Application.isPlaying)
                {
                    UnityEngine.Object.DontDestroyOnLoad(rootGo);
                }

                _uiRoot = rootGo.transform;
                _ownsRoot = true;
            }

#if UNITY_EDITOR
            WindowServiceDiagnostics.Register(this);
#endif
        }

        public UniTask<WindowHandle<TScreen>> ShowAsync<TScreen>(
            ShowOptions options = default,
            CancellationToken ct = default)
            where TScreen : UIScreen
        {
            return ShowInternalAsync<TScreen, object>(false, null, options, ct);
        }

        public UniTask<WindowHandle<TScreen>> ShowAsync<TScreen, TArgs>(
            TArgs args,
            ShowOptions options = default,
            CancellationToken ct = default)
            where TScreen : UIScreen, IWindowArgs<TArgs>
        {
            return ShowInternalAsync<TScreen, TArgs>(true, args, options, ct);
        }

        public async UniTask<TResult> ShowForResultAsync<TScreen, TResult>(
            ShowOptions options = default,
            CancellationToken ct = default)
            where TScreen : UIScreen, IResultWindow<TResult>
        {
            var handle = await ShowAsync<TScreen>(options, ct);
            try
            {
                return await handle.Screen.WaitForResultAsync(ct);
            }
            finally
            {
                if (handle.IsValid)
                {
                    await HideAsync(handle.Screen, options.Immediate, CancellationToken.None);
                }
            }
        }

        public async UniTask<TResult> ShowForResultAsync<TScreen, TArgs, TResult>(
            TArgs args,
            ShowOptions options = default,
            CancellationToken ct = default)
            where TScreen : UIScreen, IWindowArgs<TArgs>, IResultWindow<TResult>
        {
            var handle = await ShowAsync<TScreen, TArgs>(args, options, ct);
            try
            {
                return await handle.Screen.WaitForResultAsync(ct);
            }
            finally
            {
                if (handle.IsValid)
                {
                    await HideAsync(handle.Screen, options.Immediate, CancellationToken.None);
                }
            }
        }

        public async UniTask HideAsync(UIScreen screen, bool immediate = false, CancellationToken ct = default)
        {
            if (_disposed || screen == null)
            {
                return;
            }

            var index = FindRecordIndex(screen);
            if (index < 0)
            {
                return;
            }

            var record = _activeRecords[index];
            NotifyHideBegin(screen);

            try
            {
                await screen.HideAsync(immediate, ct);
            }
            finally
            {
                var currentIndex = FindRecordIndex(screen);
                if (currentIndex >= 0 && screen.State is WidgetState.Hidden or WidgetState.Disposed)
                {
                    _activeRecords.RemoveAt(currentIndex);
                    RebuildOpenedView();
                    UpdateOrderingAndFocus();
                    NotifyHidden(screen);
                    ReleaseScreenRecord(record);
                }
            }
        }

        public async UniTask HideAllAsync(bool immediate = false, CancellationToken ct = default)
        {
            if (_disposed || _activeRecords.Count == 0)
            {
                return;
            }

            var snapshot = ListPool<UIScreen>.Get();
            var tasks = ListPool<UniTask>.Get();
            try
            {
                for (var i = 0; i < _activeRecords.Count; i++)
                {
                    if (_activeRecords[i].Screen != null)
                    {
                        snapshot.Add(_activeRecords[i].Screen);
                    }
                }

                for (var i = 0; i < snapshot.Count; i++)
                {
                    tasks.Add(HideAsync(snapshot[i], immediate, ct));
                }

                await UniTask.WhenAll(tasks);
            }
            finally
            {
                ListPool<UniTask>.Release(tasks);
                ListPool<UIScreen>.Release(snapshot);
            }
        }

        public async UniTask PrewarmAsync<TScreen>(int count = 1, CancellationToken ct = default)
            where TScreen : UIScreen
        {
            ThrowIfDisposed();
            if (count <= 0)
            {
                return;
            }

            if (!_catalog.TryGetScreenRef<TScreen>(out var assetRef))
            {
                throw new InvalidOperationException($"Screen type '{typeof(TScreen).Name}' is not registered in {nameof(IWindowCatalog)}.");
            }

            using var handle = await _resourceLoader.LoadAsync(assetRef, ct);
            if (handle.IsValid)
            {
                _pool.Prewarm(handle.Asset, count);
            }
        }

        public bool TryGetOpened<TScreen>(out TScreen screen) where TScreen : UIScreen
        {
            for (var i = _activeRecords.Count - 1; i >= 0; i--)
            {
                if (_activeRecords[i].Screen is TScreen match)
                {
                    screen = match;
                    return true;
                }
            }

            screen = null;
            return false;
        }

        public TScreen GetFocused<TScreen>() where TScreen : UIScreen
        {
            return _focusCoordinator.CurrentFocused as TScreen;
        }

        public UIScreen GetFocused()
        {
            return _focusCoordinator.CurrentFocused;
        }

        public void AddObserver(IWindowLifecycleObserver observer)
        {
            if (observer != null && !_observers.Contains(observer))
            {
                _observers.Add(observer);
            }
        }

        public void RemoveObserver(IWindowLifecycleObserver observer)
        {
            if (observer != null)
            {
                _observers.Remove(observer);
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

#if UNITY_EDITOR
            WindowServiceDiagnostics.Unregister(this);
#endif

            for (var i = _activeRecords.Count - 1; i >= 0; i--)
            {
                var record = _activeRecords[i];
                if (record.Screen != null)
                {
                    record.Screen.DeInit();
                    DestroyObject(record.Screen.gameObject);
                }

                record.ResourceHandle?.Dispose();
            }

            _activeRecords.Clear();
            _openedScreensView.Clear();
            _focusCoordinator.Clear();
            _observers.Clear();

            if (_ownsPool)
            {
                _pool.Dispose();
            }

            if (_ownsLoader)
            {
                _resourceLoader.Dispose();
            }

            if (_ownsRoot && _uiRoot != null)
            {
                DestroyObject(_uiRoot.gameObject);
            }

            if (_ownsConfig && _config != null)
            {
                DestroyObject(_config);
            }
        }

        private async UniTask<WindowHandle<TScreen>> ShowInternalAsync<TScreen, TArgs>(
            bool hasArgs,
            TArgs args,
            ShowOptions options,
            CancellationToken ct)
            where TScreen : UIScreen
        {
            ThrowIfDisposed();

            if (!_catalog.TryGetScreenRef<TScreen>(out var assetRef))
            {
                throw new InvalidOperationException($"Screen type '{typeof(TScreen).Name}' is not registered in {nameof(IWindowCatalog)}.");
            }

            var handle = await _resourceLoader.LoadAsync(assetRef, ct);
            if (!handle.IsValid || !(handle.Asset is TScreen prefab))
            {
                handle.Dispose();
                throw new InvalidOperationException($"Failed to load screen prefab of type '{typeof(TScreen).Name}'.");
            }

            var prefs = prefab.Preferences;
            var singleInstance = options.SingleInstanceOverride ?? prefs.SingleInstance;

            if (singleInstance && TryGetOpened<TScreen>(out var existing))
            {
                handle.Dispose();

                if (hasArgs && existing is IWindowArgs<TArgs> existingWithArgs)
                {
                    existingWithArgs.SetArgs(args);
                }

                var existingRecord = _activeRecords[FindRecordIndex(existing)];
                existingRecord.ActiveLayer = options.LayerOverride ?? prefs.Layer;
                existingRecord.OpenSequence = _nextSequence++;
                existing.ActiveLayer = existingRecord.ActiveLayer;
                existing.AddedToHistory = options.AddToHistory || prefs.AddToHistory;

                UpdateOrderingAndFocus();
                if (!existing.IsVisible)
                {
                    NotifyShowBegin(existing);
                    await existing.ShowAsync(options.Immediate, ct);
                    UpdateOrderingAndFocus();
                    NotifyShown(existing);
                }

                return new WindowHandle<TScreen>(this, existing);
            }

            TScreen instance = null;
            var registered = false;
            try
            {
                instance = _pool.Spawn(prefab, _uiRoot);
                var layer = options.LayerOverride ?? prefs.Layer;
                instance.ActiveLayer = layer;
                instance.AddedToHistory = options.AddToHistory || prefs.AddToHistory;

                await instance.InitializeAsync(_serviceProvider, _resourceLoader, _pool, ct);
                ct.ThrowIfCancellationRequested();

                if (hasArgs && instance is IWindowArgs<TArgs> targetWithArgs)
                {
                    targetWithArgs.SetArgs(args);
                }

                var record = new ScreenRecord
                {
                    Screen = instance,
                    ResourceHandle = handle,
                    ActiveLayer = layer,
                    OpenSequence = _nextSequence++
                };

                _activeRecords.Add(record);
                registered = true;
                RebuildOpenedView();

                var sortingLayer = prefs.OverrideSortingLayer ? prefs.SortingLayerName : _config.DefaultSortingLayerName;
                instance.ConfigureCanvas(
                    prefs.RenderMode,
                    _uiCamera,
                    _config.GetSortingOrder(layer, 0),
                    prefs.OverrideSortingLayer || !string.IsNullOrEmpty(_config.DefaultSortingLayerName),
                    sortingLayer);

                NotifyCreated(instance);
                UpdateOrderingAndFocus();

                NotifyShowBegin(instance);
                await instance.ShowAsync(options.Immediate, ct);

                UpdateOrderingAndFocus();
                NotifyShown(instance);

                return new WindowHandle<TScreen>(this, instance);
            }
            catch
            {
                if (registered && instance != null)
                {
                    var idx = FindRecordIndex(instance);
                    if (idx >= 0)
                    {
                        _activeRecords.RemoveAt(idx);
                        RebuildOpenedView();
                        UpdateOrderingAndFocus();
                    }
                }

                if (instance != null)
                {
                    if (prefab.Preferences.PoolInstance)
                    {
                        _pool.Return(instance);
                    }
                    else
                    {
                        instance.DeInit();
                        DestroyObject(instance.gameObject);
                    }
                }

                handle.Dispose();
                throw;
            }
        }

        private void ReleaseScreenRecord(ScreenRecord record)
        {
            var screen = record.Screen;
            if (screen != null)
            {
                if (screen.Preferences.PoolInstance)
                {
                    _pool.Return(screen);
                }
                else
                {
                    screen.DeInit();
                    DestroyObject(screen.gameObject);
                    NotifyDestroyed(screen);
                }
            }

            record.ResourceHandle?.Dispose();
        }

        private int FindRecordIndex(UIScreen screen)
        {
            for (var i = 0; i < _activeRecords.Count; i++)
            {
                if (ReferenceEquals(_activeRecords[i].Screen, screen))
                {
                    return i;
                }
            }

            return -1;
        }

        private void RebuildOpenedView()
        {
            _openedScreensView.Clear();
            for (var i = 0; i < _activeRecords.Count; i++)
            {
                if (_activeRecords[i].Screen != null)
                {
                    _openedScreensView.Add(_activeRecords[i].Screen);
                }
            }
        }

        private void UpdateOrderingAndFocus()
        {
            _layerCoordinator.SortAndApplyOrders(_activeRecords, _config);
            _layerCoordinator.UpdateFullCoverageCulling(_activeRecords);
            _focusCoordinator.UpdateFocus(_activeRecords, _observers);
        }

        private void NotifyCreated(UIScreen screen)
        {
            for (var i = 0; i < _observers.Count; i++)
            {
                _observers[i]?.OnScreenCreated(screen);
            }
        }

        private void NotifyShowBegin(UIScreen screen)
        {
            for (var i = 0; i < _observers.Count; i++)
            {
                _observers[i]?.OnScreenShowBegin(screen);
            }
        }

        private void NotifyShown(UIScreen screen)
        {
            for (var i = 0; i < _observers.Count; i++)
            {
                _observers[i]?.OnScreenShown(screen);
            }
        }

        private void NotifyHideBegin(UIScreen screen)
        {
            for (var i = 0; i < _observers.Count; i++)
            {
                _observers[i]?.OnScreenHideBegin(screen);
            }
        }

        private void NotifyHidden(UIScreen screen)
        {
            for (var i = 0; i < _observers.Count; i++)
            {
                _observers[i]?.OnScreenHidden(screen);
            }
        }

        private void NotifyDestroyed(UIScreen screen)
        {
            for (var i = 0; i < _observers.Count; i++)
            {
                _observers[i]?.OnScreenDestroyed(screen);
            }
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(WindowService));
            }
        }

        private static void DestroyObject(UnityEngine.Object obj)
        {
            if (obj == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(obj);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(obj);
            }
        }
    }
}
