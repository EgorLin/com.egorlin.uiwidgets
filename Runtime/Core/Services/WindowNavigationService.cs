using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace EgorLin.UIWidgets.Core
{
    public interface IWindowNavigationService : IDisposable
    {
        int Depth { get; }
        void Push(UIScreen screen);
        UniTask<bool> TryPopAsync(bool immediate = false, CancellationToken ct = default);
        void Clear();
    }

    public sealed class WindowNavigationService : IWindowNavigationService, IWindowLifecycleObserver
    {
        private readonly IWindowService _windowService;
        private readonly List<UIScreen> _stack = new List<UIScreen>();
        private bool _disposed;

        public int Depth
        {
            get
            {
                PruneInvalid();
                return _stack.Count;
            }
        }

        public WindowNavigationService(IWindowService windowService)
        {
            _windowService = windowService ?? throw new ArgumentNullException(nameof(windowService));
            _windowService.AddObserver(this);
        }

        public void Push(UIScreen screen)
        {
            if (_disposed || screen == null)
            {
                return;
            }

            _stack.Remove(screen);
            _stack.Add(screen);
        }

        public async UniTask<bool> TryPopAsync(bool immediate = false, CancellationToken ct = default)
        {
            if (_disposed)
            {
                return false;
            }

            PruneInvalid();
            if (_stack.Count == 0)
            {
                return false;
            }

            var top = _stack[_stack.Count - 1];
            _stack.RemoveAt(_stack.Count - 1);

            await _windowService.HideAsync(top, immediate, ct);
            return true;
        }

        public void Clear()
        {
            _stack.Clear();
        }

        public void OnScreenShowBegin(UIScreen screen)
        {
            if (screen != null && screen.AddedToHistory)
            {
                Push(screen);
            }
        }

        public void OnScreenHidden(UIScreen screen)
        {
            if (screen != null)
            {
                _stack.Remove(screen);
            }
        }

        public void OnScreenDestroyed(UIScreen screen)
        {
            if (screen != null)
            {
                _stack.Remove(screen);
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _stack.Clear();
            _windowService.RemoveObserver(this);
        }

        private void PruneInvalid()
        {
            for (var i = _stack.Count - 1; i >= 0; i--)
            {
                var screen = _stack[i];
                if (screen == null || screen.State is WidgetState.Hidden or WidgetState.Disposed)
                {
                    _stack.RemoveAt(i);
                }
            }
        }
    }
}
