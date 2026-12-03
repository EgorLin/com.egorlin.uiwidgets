using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace EgorLin.UIWidgets.Core
{
    public readonly struct WindowHandle<TScreen> : IEquatable<WindowHandle<TScreen>> where TScreen : UIScreen
    {
        private readonly IWindowService _service;

        public TScreen Screen { get; }
        public uint Generation { get; }

        public bool IsValid => Screen != null && Screen.Generation == Generation && Screen.State != WidgetState.Disposed;

        internal WindowHandle(IWindowService service, TScreen screen)
        {
            _service = service;
            Screen = screen;
            Generation = screen != null ? screen.Generation : 0;
        }

        public UniTask HideAsync(bool immediate = false, CancellationToken ct = default)
        {
            return IsValid && _service != null
                ? _service.HideAsync(Screen, immediate, ct)
                : UniTask.CompletedTask;
        }

        public bool Equals(WindowHandle<TScreen> other)
        {
            return ReferenceEquals(Screen, other.Screen) && Generation == other.Generation;
        }

        public override bool Equals(object obj) => obj is WindowHandle<TScreen> other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                return ((Screen != null ? Screen.GetHashCode() : 0) * 397) ^ (int)Generation;
            }
        }

        public static bool operator ==(WindowHandle<TScreen> left, WindowHandle<TScreen> right) => left.Equals(right);
        public static bool operator !=(WindowHandle<TScreen> left, WindowHandle<TScreen> right) => !left.Equals(right);

        public static implicit operator TScreen(WindowHandle<TScreen> handle) => handle.Screen;
    }
}
