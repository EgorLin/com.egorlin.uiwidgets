using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Pool;

namespace EgorLin.UIWidgets.Core
{
    [RequireComponent(typeof(RectTransform))]
    public class UIWidget : MonoBehaviour
    {
        [SerializeReference] private IWidgetModule[] _modules = Array.Empty<IWidgetModule>();
        [SerializeField] private bool _hiddenByDefault;

        private readonly List<UIWidget> _subWidgets = new List<UIWidget>();

        private RectTransform _rectTransform;
        private IWidgetTransition _transition;
        private CancellationTokenSource _deInitCts;
        private CancellationTokenSource _hideCts;
        private CancellationTokenSource _transitionCts;
        private bool _hiddenByParent;

        public RectTransform RectTransform => _rectTransform != null ? _rectTransform : (_rectTransform = (RectTransform)transform);
        public WidgetState State { get; private set; } = WidgetState.Uninitialized;
        public uint Generation { get; internal set; }
        public bool IsVisible => State is WidgetState.Showing or WidgetState.Shown;
        public bool IsInitialized => State is >= WidgetState.Initialized and < WidgetState.Disposed;
        public bool HiddenByDefault => _hiddenByDefault;
        public IReadOnlyList<UIWidget> SubWidgets => _subWidgets;
        public IReadOnlyList<IWidgetModule> Modules => _modules ?? Array.Empty<IWidgetModule>();

        public CancellationToken HideToken
        {
            get
            {
                if (State == WidgetState.Disposed)
                {
                    return new CancellationToken(true);
                }

                _hideCts ??= CreateLinkedToDeInit();
                return _hideCts.Token;
            }
        }

        public CancellationToken DeInitToken
        {
            get
            {
                if (State == WidgetState.Disposed)
                {
                    return new CancellationToken(true);
                }

                _deInitCts ??= new CancellationTokenSource();
                return _deInitCts.Token;
            }
        }

        protected IWidgetServiceProvider Services { get; private set; } = NullWidgetServiceProvider.Instance;
        protected IResourceLoader ResourceLoader { get; private set; }
        protected IWindowPool Pool { get; private set; }

        public bool TryGetModule<T>(out T module) where T : class
        {
            var modules = _modules;
            if (modules != null)
            {
                for (var i = 0; i < modules.Length; i++)
                {
                    if (modules[i] is T match)
                    {
                        module = match;
                        return true;
                    }
                }
            }

            module = null;
            return false;
        }

        public T GetModule<T>() where T : class
        {
            return TryGetModule<T>(out var module) ? module : null;
        }

        protected void NotifyInteractableChanged(bool interactable)
        {
            var modules = _modules;
            if (modules == null)
            {
                return;
            }

            for (var i = 0; i < modules.Length; i++)
            {
                modules[i]?.OnInteractableChanged(interactable);
            }
        }

        internal void SetModulesForTests(params IWidgetModule[] modules)
        {
            _modules = modules ?? Array.Empty<IWidgetModule>();
        }

        internal void SetHiddenByDefaultForTests(bool hidden)
        {
            _hiddenByDefault = hidden;
        }

        public void RegisterSubWidget(UIWidget child)
        {
            if (child != null && child != this && !_subWidgets.Contains(child))
            {
                _subWidgets.Add(child);
            }
        }

        public void UnregisterSubWidget(UIWidget child)
        {
            if (child != null)
            {
                _subWidgets.Remove(child);
            }
        }

        public void SetVisible()
        {
            if (this != null && gameObject != null)
            {
                gameObject.SetActive(true);
            }
        }

        public void SetInvisible()
        {
            if (this != null && gameObject != null)
            {
                gameObject.SetActive(false);
            }
        }

        public void SetVisibleHierarchy()
        {
            SetVisible();
            for (var i = _subWidgets.Count - 1; i >= 0; i--)
            {
                var child = _subWidgets[i];
                if (child == null)
                {
                    _subWidgets.RemoveAt(i);
                    continue;
                }

                child.SetVisibleHierarchy();
            }
        }

        public void SetInvisibleHierarchy()
        {
            SetInvisible();
            for (var i = _subWidgets.Count - 1; i >= 0; i--)
            {
                var child = _subWidgets[i];
                if (child == null)
                {
                    _subWidgets.RemoveAt(i);
                    continue;
                }

                child.SetInvisibleHierarchy();
            }
        }

        internal async UniTask InitializeAsync(
            IWidgetServiceProvider services,
            IResourceLoader loader,
            IWindowPool pool,
            CancellationToken ct)
        {
            if (State is >= WidgetState.Initialized and < WidgetState.Disposed)
            {
                return;
            }

            if (State == WidgetState.Disposed)
            {
                return;
            }

            State = WidgetState.Initializing;
            Services = services ?? NullWidgetServiceProvider.Instance;
            ResourceLoader = loader;
            Pool = pool;
            _rectTransform = (RectTransform)transform;
            _transition = ResolveTransition();

            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct, DeInitToken);
            var linkedToken = linkedCts.Token;

            var modules = _modules;
            if (modules != null)
            {
                for (var i = 0; i < modules.Length; i++)
                {
                    var module = modules[i];
                    if (module == null)
                    {
                        continue;
                    }

                    module.Bind(this, Services);
                    await module.OnInitAsync(linkedToken);
                }
            }

            var childWidgets = ListPool<UIWidget>.Get();
            try
            {
                CollectDirectChildWidgets(transform, childWidgets);
                for (var i = 0; i < childWidgets.Count; i++)
                {
                    if (State == WidgetState.Disposed || linkedToken.IsCancellationRequested)
                    {
                        return;
                    }

                    var childWidget = childWidgets[i];
                    if (childWidget == null)
                    {
                        continue;
                    }

                    RegisterSubWidget(childWidget);
                    if (childWidget.State == WidgetState.Uninitialized)
                    {
                        await childWidget.InitializeAsync(Services, ResourceLoader, Pool, linkedToken);
                    }
                }
            }
            finally
            {
                ListPool<UIWidget>.Release(childWidgets);
            }

            if (State == WidgetState.Disposed || linkedToken.IsCancellationRequested)
            {
                return;
            }

            await OnInitAsync(Services, linkedToken);

            if (State == WidgetState.Disposed || linkedToken.IsCancellationRequested)
            {
                return;
            }

            State = WidgetState.Initialized;

            if (_hiddenByDefault)
            {
                _transition?.SetHiddenImmediate();
                gameObject.SetActive(false);
                State = WidgetState.Hidden;
            }
        }

        public void Show(bool immediate = false) => ShowAsync(immediate).Forget();
        public void Hide(bool immediate = false) => HideAsync(immediate).Forget();
        public void ShowHide(bool visible, bool immediate = false)
        {
            if (visible)
            {
                Show(immediate);
            }
            else
            {
                Hide(immediate);
            }
        }

        public async UniTask ShowAsync(bool immediate = false, CancellationToken ct = default)
        {
            if (State == WidgetState.Disposed)
            {
                return;
            }

            if (State == WidgetState.Uninitialized)
            {
                await InitializeAsync(Services, ResourceLoader, Pool, ct);
                if (State == WidgetState.Disposed)
                {
                    return;
                }
            }

            CancelAndDispose(ref _transitionCts);
            if (_hideCts == null || _hideCts.IsCancellationRequested)
            {
                CancelAndDispose(ref _hideCts);
                _hideCts = CreateLinkedToDeInit();
            }

            _transitionCts = ct.CanBeCanceled
                ? CancellationTokenSource.CreateLinkedTokenSource(ct, DeInitToken)
                : CreateLinkedToDeInit();
            var transToken = _transitionCts.Token;

            State = WidgetState.Showing;
            gameObject.SetActive(true);

            OnShowBegin();
            var modules = _modules;
            if (modules != null)
            {
                for (var i = 0; i < modules.Length; i++)
                {
                    modules[i]?.OnShowBegin();
                }
            }

            if (immediate || _transition == null)
            {
                _transition?.SetShownImmediate();
            }
            else
            {
                try
                {
                    await _transition.PlayShowAsync(transToken);
                }
                catch (OperationCanceledException)
                {
                    if (ct.IsCancellationRequested)
                    {
                        throw;
                    }

                    return;
                }
            }

            if (transToken.IsCancellationRequested || State != WidgetState.Showing)
            {
                return;
            }

            State = WidgetState.Shown;
            for (var i = _subWidgets.Count - 1; i >= 0; i--)
            {
                if (transToken.IsCancellationRequested || State == WidgetState.Disposed)
                {
                    return;
                }

                var child = _subWidgets[i];
                if (child == null)
                {
                    _subWidgets.RemoveAt(i);
                    continue;
                }

                if (child.State == WidgetState.Initialized || child._hiddenByParent)
                {
                    child._hiddenByParent = false;
                    await child.ShowAsync(immediate, transToken);
                }
            }

            if (transToken.IsCancellationRequested || State != WidgetState.Shown)
            {
                return;
            }

            OnShowEnd();
            if (modules != null)
            {
                for (var i = 0; i < modules.Length; i++)
                {
                    modules[i]?.OnShowEnd();
                }
            }
        }

        public async UniTask HideAsync(bool immediate = false, CancellationToken ct = default)
        {
            if (State is WidgetState.Hidden or WidgetState.Disposed or WidgetState.Uninitialized)
            {
                return;
            }

            CancelAndDispose(ref _transitionCts);
            CancelAndDispose(ref _hideCts);

            _transitionCts = ct.CanBeCanceled
                ? CancellationTokenSource.CreateLinkedTokenSource(ct, DeInitToken)
                : CreateLinkedToDeInit();
            var transToken = _transitionCts.Token;

            State = WidgetState.Hiding;

            OnHideBegin();
            var modules = _modules;
            if (modules != null)
            {
                for (var i = 0; i < modules.Length; i++)
                {
                    modules[i]?.OnHideBegin();
                }
            }

            if (immediate || _transition == null)
            {
                _transition?.SetHiddenImmediate();
            }
            else
            {
                try
                {
                    await _transition.PlayHideAsync(transToken);
                }
                catch (OperationCanceledException)
                {
                    if (ct.IsCancellationRequested)
                    {
                        throw;
                    }

                    return;
                }
            }

            if (transToken.IsCancellationRequested || State != WidgetState.Hiding)
            {
                return;
            }

            for (var i = _subWidgets.Count - 1; i >= 0; i--)
            {
                if (transToken.IsCancellationRequested || State == WidgetState.Disposed)
                {
                    return;
                }

                var child = _subWidgets[i];
                if (child == null)
                {
                    _subWidgets.RemoveAt(i);
                    continue;
                }

                if (child.IsVisible)
                {
                    child._hiddenByParent = true;
                    await child.HideAsync(immediate, transToken);
                }
            }

            if (transToken.IsCancellationRequested || State != WidgetState.Hiding)
            {
                return;
            }

            gameObject.SetActive(false);
            State = WidgetState.Hidden;

            OnHideEnd();
            if (modules != null)
            {
                for (var i = 0; i < modules.Length; i++)
                {
                    modules[i]?.OnHideEnd();
                }
            }
        }

        internal void NotifyPoolGet()
        {
            if (State == WidgetState.Hidden)
            {
                State = WidgetState.Initialized;
            }

            OnPoolGet();
            var modules = _modules;
            if (modules != null)
            {
                for (var i = 0; i < modules.Length; i++)
                {
                    modules[i]?.OnPoolGet();
                }
            }
        }

        internal void NotifyPoolReturn()
        {
            _hiddenByParent = false;
            CancelAndDispose(ref _transitionCts);
            CancelAndDispose(ref _hideCts);

            OnPoolReturn();
            var modules = _modules;
            if (modules != null)
            {
                for (var i = 0; i < modules.Length; i++)
                {
                    modules[i]?.OnPoolReturn();
                }
            }
        }

        public void DeInit()
        {
            if (State == WidgetState.Disposed)
            {
                return;
            }

            State = WidgetState.Disposed;
            CancelAndDispose(ref _transitionCts);
            CancelAndDispose(ref _hideCts);
            CancelAndDispose(ref _deInitCts);

            OnDeInit();
            var modules = _modules;
            if (modules != null)
            {
                for (var i = 0; i < modules.Length; i++)
                {
                    modules[i]?.OnDeInit();
                }
            }
        }

        protected virtual void OnDestroy()
        {
            DeInit();
        }

        protected virtual UniTask OnInitAsync(IWidgetServiceProvider services, CancellationToken ct) => UniTask.CompletedTask;
        protected virtual void OnShowBegin() { }
        protected virtual void OnShowEnd() { }
        protected virtual void OnHideBegin() { }
        protected virtual void OnHideEnd() { }
        protected virtual void OnPoolGet() { }
        protected virtual void OnPoolReturn() { }
        protected virtual void OnDeInit() { }

        private static void CollectDirectChildWidgets(Transform parent, List<UIWidget> results)
        {
            if (parent == null)
            {
                return;
            }

            var childCount = parent.childCount;
            for (var i = 0; i < childCount; i++)
            {
                var child = parent.GetChild(i);
                if (child.TryGetComponent<UIWidget>(out var widget))
                {
                    results.Add(widget);
                }
                else
                {
                    CollectDirectChildWidgets(child, results);
                }
            }
        }

        private IWidgetTransition ResolveTransition()
        {
            if (TryGetModule<IWidgetTransition>(out var moduleTransition))
            {
                return moduleTransition;
            }

            return GetComponent<IWidgetTransition>();
        }

        private CancellationTokenSource CreateLinkedToDeInit()
        {
            return CancellationTokenSource.CreateLinkedTokenSource(DeInitToken);
        }

        private static void CancelAndDispose(ref CancellationTokenSource cts)
        {
            if (cts == null)
            {
                return;
            }

            if (!cts.IsCancellationRequested)
            {
                cts.Cancel();
            }

            cts.Dispose();
            cts = null;
        }
    }
}
