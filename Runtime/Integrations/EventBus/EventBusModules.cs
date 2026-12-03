#if UIWIDGETS_EVENTBUS
using System;
using EgorLin.EventBus.Bus;
using EgorLin.UIWidgets.Components;
using EgorLin.UIWidgets.Core;

namespace EgorLin.UIWidgets.EventBus
{
    [Serializable]
    public abstract class EventBusScreenModule : ScreenModule
    {
        protected IEventBusPublisher Publisher { get; private set; }
        protected IEventBusListener Listener { get; private set; }

        protected override void OnBind()
        {
            Services.TryResolve<IEventBusPublisher>(out var publisher);
            Services.TryResolve<IEventBusListener>(out var listener);
            Publisher = publisher;
            Listener = listener;
        }
    }

    [Serializable]
    public abstract class EventBusButtonModule : ButtonModule
    {
        protected IEventBusPublisher Publisher { get; private set; }

        protected override void OnBind()
        {
            Services.TryResolve<IEventBusPublisher>(out var publisher);
            Publisher = publisher;
        }
    }
}
#endif
