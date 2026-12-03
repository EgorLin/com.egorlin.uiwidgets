using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace EgorLin.UIWidgets.Core
{
    [DisallowMultipleComponent]
    public abstract class UIScreen : UIWidget
    {
        [SerializeField] private WindowPreferences _preferences = WindowPreferences.Default;

        private Canvas _cachedCanvas;
        private GraphicRaycaster _cachedRaycaster;
        private Vector2 _lastCanvasSize;
        private float _lastCanvasScale;

        public WindowPreferences Preferences => _preferences;
        public int ActiveLayer { get; internal set; }
        public bool AddedToHistory { get; internal set; }
        public FocusState FocusState { get; private set; } = FocusState.None;
        public bool IsRendered { get; private set; } = true;

        public virtual Canvas Canvas
        {
            get
            {
                if (this == null)
                {
                    return null;
                }

                if (_cachedCanvas == null)
                {
                    _cachedCanvas = GetComponent<Canvas>();
                    if (_cachedCanvas == null)
                    {
                        _cachedCanvas = GetComponentInChildren<Canvas>(true);
                    }
                }

                return _cachedCanvas;
            }
        }

        public Camera Camera
        {
            get
            {
                var canvas = Canvas;
                return canvas != null ? canvas.worldCamera : null;
            }
        }

        internal void SetPreferencesForTests(WindowPreferences preferences)
        {
            _preferences = preferences;
        }

        internal void ConfigureCanvas(
            RenderMode renderMode,
            Camera uiCamera,
            int sortingOrder,
            bool overrideSortingLayer,
            string sortingLayerName)
        {
            var canvas = Canvas;
            if (canvas == null)
            {
                return;
            }

            canvas.renderMode = renderMode;
            canvas.worldCamera = renderMode == RenderMode.ScreenSpaceOverlay ? null : uiCamera;
            canvas.overrideSorting = true;
            canvas.sortingOrder = sortingOrder;

            if (overrideSortingLayer && !string.IsNullOrEmpty(sortingLayerName))
            {
                canvas.sortingLayerName = sortingLayerName;
            }
        }

        internal void SetSortingOrder(int sortingOrder)
        {
            var canvas = Canvas;
            if (canvas != null)
            {
                canvas.sortingOrder = sortingOrder;
            }
        }

        public void SetRendered(bool rendered)
        {
            IsRendered = rendered;

            var canvas = Canvas;
            if (canvas != null)
            {
                canvas.enabled = rendered;
                if (_cachedRaycaster == null)
                {
                    _cachedRaycaster = canvas.GetComponent<GraphicRaycaster>();
                }

                if (_cachedRaycaster != null)
                {
                    _cachedRaycaster.enabled = rendered;
                }
            }
        }

        internal void SetFocusState(FocusState state)
        {
            if (FocusState == state)
            {
                return;
            }

            FocusState = state;
            var modules = Modules;

            if (state == FocusState.Focused)
            {
                OnFocusGained();
                for (var i = 0; i < modules.Count; i++)
                {
                    if (modules[i] is IScreenModule screenModule)
                    {
                        screenModule.OnFocusGained();
                    }
                }
            }
            else if (state == FocusState.Unfocused)
            {
                OnFocusLost();
                for (var i = 0; i < modules.Count; i++)
                {
                    if (modules[i] is IScreenModule screenModule)
                    {
                        screenModule.OnFocusLost();
                    }
                }
            }
        }

        protected virtual void OnFocusGained() { }
        protected virtual void OnFocusLost() { }
        protected virtual void OnCanvasChanged(Vector2 size, float scaleFactor) { }

        protected override void OnPoolReturn()
        {
            base.OnPoolReturn();
            FocusState = FocusState.None;
            AddedToHistory = false;
            IsRendered = true;
        }

        private void OnRectTransformDimensionsChange()
        {
            var canvas = Canvas;
            if (canvas == null)
            {
                return;
            }

            var size = RectTransform.rect.size;
            var scale = canvas.scaleFactor;

            if (size == _lastCanvasSize && Mathf.Approximately(scale, _lastCanvasScale))
            {
                return;
            }

            _lastCanvasSize = size;
            _lastCanvasScale = scale;

            OnCanvasChanged(size, scale);
            var modules = Modules;
            for (var i = 0; i < modules.Count; i++)
            {
                if (modules[i] is IScreenModule screenModule)
                {
                    screenModule.OnCanvasChanged(size, scale);
                }
            }
        }
    }

    public abstract class UIScreen<TResult> : UIScreen, IResultWindow<TResult>
    {
        private UniTaskCompletionSource<TResult> _resultSource;

        protected void SetResult(TResult result)
        {
            var source = _resultSource;
            _resultSource = null;
            source?.TrySetResult(result);
        }

        protected void CancelResult()
        {
            var source = _resultSource;
            _resultSource = null;
            source?.TrySetCanceled();
        }

        public UniTask<TResult> WaitForResultAsync(CancellationToken ct = default)
        {
            _resultSource ??= new UniTaskCompletionSource<TResult>();
            return ct.CanBeCanceled ? _resultSource.Task.AttachExternalCancellation(ct) : _resultSource.Task;
        }

        protected override void OnHideEnd()
        {
            base.OnHideEnd();
            CancelResult();
        }

        protected override void OnPoolReturn()
        {
            base.OnPoolReturn();
            CancelResult();
        }

        protected override void OnDeInit()
        {
            base.OnDeInit();
            CancelResult();
        }
    }
}
