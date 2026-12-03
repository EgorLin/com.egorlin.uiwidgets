#if UIWIDGETS_EVENTBUS
using System;
using EgorLin.EventBus.Bus;
using EgorLin.UIWidgets.Core;

namespace EgorLin.UIWidgets.EventBus
{
    public sealed class WindowEventBusObserver : IWindowLifecycleObserver, IDisposable
    {
        private readonly IWindowService _windowService;
        private readonly IEventBusPublisher _publisher;
        private bool _disposed;

        public WindowEventBusObserver(IWindowService windowService, IEventBusPublisher publisher)
        {
            _windowService = windowService ?? throw new ArgumentNullException(nameof(windowService));
            _publisher = publisher ?? throw new ArgumentNullException(nameof(publisher));
            _windowService.AddObserver(this);
        }

        public void OnScreenCreated(UIScreen screen) => _publisher.Publish(UIWidgetsEvents.OnScreenCreated, screen);
        public void OnScreenShowBegin(UIScreen screen) => _publisher.Publish(UIWidgetsEvents.OnScreenShowBegin, screen);
        public void OnScreenShown(UIScreen screen) => _publisher.Publish(UIWidgetsEvents.OnScreenShown, screen);
        public void OnScreenHideBegin(UIScreen screen) => _publisher.Publish(UIWidgetsEvents.OnScreenHideBegin, screen);
        public void OnScreenHidden(UIScreen screen) => _publisher.Publish(UIWidgetsEvents.OnScreenHidden, screen);

        public void OnScreenFocusChanged(UIScreen screen, FocusState focusState)
        {
            var evt = new ScreenFocusEvent(screen, focusState);
            _publisher.Publish(UIWidgetsEvents.OnScreenFocusChanged, in evt);
        }

        public void OnScreenDestroyed(UIScreen screen) => _publisher.Publish(UIWidgetsEvents.OnScreenDestroyed, screen);

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _windowService.RemoveObserver(this);
        }
    }
}
#endif
