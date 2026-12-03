using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace EgorLin.UIWidgets.Core
{
    public interface IWindowService : IDisposable
    {
        IReadOnlyList<UIScreen> OpenedScreens { get; }

        UniTask<WindowHandle<TScreen>> ShowAsync<TScreen>(
            ShowOptions options = default,
            CancellationToken ct = default)
            where TScreen : UIScreen;

        UniTask<WindowHandle<TScreen>> ShowAsync<TScreen, TArgs>(
            TArgs args,
            ShowOptions options = default,
            CancellationToken ct = default)
            where TScreen : UIScreen, IWindowArgs<TArgs>;

        UniTask<TResult> ShowForResultAsync<TScreen, TResult>(
            ShowOptions options = default,
            CancellationToken ct = default)
            where TScreen : UIScreen, IResultWindow<TResult>;

        UniTask<TResult> ShowForResultAsync<TScreen, TArgs, TResult>(
            TArgs args,
            ShowOptions options = default,
            CancellationToken ct = default)
            where TScreen : UIScreen, IWindowArgs<TArgs>, IResultWindow<TResult>;

        UniTask HideAsync(UIScreen screen, bool immediate = false, CancellationToken ct = default);
        UniTask HideAllAsync(bool immediate = false, CancellationToken ct = default);
        UniTask PrewarmAsync<TScreen>(int count = 1, CancellationToken ct = default) where TScreen : UIScreen;

        bool TryGetOpened<TScreen>(out TScreen screen) where TScreen : UIScreen;
        TScreen GetFocused<TScreen>() where TScreen : UIScreen;
        UIScreen GetFocused();

        void AddObserver(IWindowLifecycleObserver observer);
        void RemoveObserver(IWindowLifecycleObserver observer);
    }
}
