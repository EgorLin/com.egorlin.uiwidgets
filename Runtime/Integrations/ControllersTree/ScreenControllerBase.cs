#if UIWIDGETS_CONTROLLERSTREE
using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using EgorLin.ControllersTree.Controllers;
using EgorLin.ControllersTree.Interfaces;
using EgorLin.UIWidgets.Core;

namespace EgorLin.UIWidgets.ControllersTree
{
    public abstract class ScreenControllerBase<TScreen> : ControllerBase where TScreen : UIScreen
    {
        private CancellationTokenSource _screenCts;

        protected IWindowService WindowService { get; }
        protected WindowHandle<TScreen> Handle { get; private set; }
        protected TScreen Screen => Handle.Screen;
        protected CancellationToken ScreenToken => _screenCts != null ? _screenCts.Token : CancellationToken.None;
        protected virtual bool ImmediateHideOnStop => false;

        protected ScreenControllerBase(IControllerFactory controllerFactory, IWindowService windowService)
            : base(controllerFactory)
        {
            WindowService = windowService ?? throw new ArgumentNullException(nameof(windowService));
        }

        protected async UniTask<TScreen> OpenScreenAsync(ShowOptions options = default, CancellationToken ct = default)
        {
            ResetScreenCts(ct);
            Handle = await WindowService.ShowAsync<TScreen>(options, ScreenToken);
            return Handle.Screen;
        }

        protected void SetHandle(WindowHandle<TScreen> handle)
        {
            Handle = handle;
        }

        protected async UniTask CloseScreenAsync(bool immediate = false, CancellationToken ct = default)
        {
            var handle = Handle;
            Handle = default;
            CancelAndDisposeCts();
            if (handle.IsValid)
            {
                await handle.HideAsync(immediate, ct);
            }
        }

        protected override void OnStop()
        {
            var handle = Handle;
            Handle = default;
            CancelAndDisposeCts();

            if (handle.IsValid)
            {
                handle.HideAsync(ImmediateHideOnStop).Forget();
            }
        }

        protected void ResetScreenCts(CancellationToken externalCt)
        {
            CancelAndDisposeCts();
            _screenCts = externalCt.CanBeCanceled
                ? CancellationTokenSource.CreateLinkedTokenSource(externalCt)
                : new CancellationTokenSource();
        }

        private void CancelAndDisposeCts()
        {
            if (_screenCts == null)
            {
                return;
            }

            if (!_screenCts.IsCancellationRequested)
            {
                _screenCts.Cancel();
            }

            _screenCts.Dispose();
            _screenCts = null;
        }
    }

    public abstract class ScreenControllerBase<TScreen, TArgs> : ScreenControllerBase<TScreen>
        where TScreen : UIScreen, IWindowArgs<TArgs>
    {
        protected ScreenControllerBase(IControllerFactory controllerFactory, IWindowService windowService)
            : base(controllerFactory, windowService)
        {
        }

        protected async UniTask<TScreen> OpenScreenAsync(
            TArgs args,
            ShowOptions options = default,
            CancellationToken ct = default)
        {
            ResetScreenCts(ct);
            var handle = await WindowService.ShowAsync<TScreen, TArgs>(args, options, ScreenToken);
            SetHandle(handle);
            return handle.Screen;
        }
    }
}
#endif
