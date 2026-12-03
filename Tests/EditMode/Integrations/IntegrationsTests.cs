#if UIWIDGETS_DISOLATED && UIWIDGETS_EVENTBUS && UIWIDGETS_URP
using EgorLin.DIsolated.Core;
using EgorLin.EventBus.Bus;
using EgorLin.EventBus.Keys;
using EgorLin.EventBus.Subscriptions;
using EgorLin.UIWidgets.Core;
using EgorLin.UIWidgets.DIsolated;
using EgorLin.UIWidgets.EventBus;
using EgorLin.UIWidgets.URP;
using NUnit.Framework;
using UnityEngine;

namespace EgorLin.UIWidgets.Tests.Integrations
{
    public class IntegrationsTests
    {
        private sealed class FakeEventBusPublisher : IEventBusPublisher
        {
            public int CreatedCount;
            public int FocusCount;

            public void Publish(KeyEvent key) { }

            public void Publish<T>(KeyEvent<T> key, in T value)
            {
                if (key.Equals(UIWidgetsEvents.OnScreenCreated))
                {
                    CreatedCount++;
                }
                else if (key.Equals(UIWidgetsEvents.OnScreenFocusChanged))
                {
                    FocusCount++;
                }
            }
        }

        private sealed class DummyScreen : UIScreen { }

        [Test]
        public void DiWidgetServiceProvider_ResolvesAndTryResolvesWithoutExceptions()
        {
            var container = new DiContainer();
            container.BindInstance("HelloDI");

            var provider = new DiWidgetServiceProvider(container);
            Assert.IsTrue(provider.TryResolve<string>(out var value));
            Assert.AreEqual("HelloDI", value);
            Assert.IsFalse(provider.TryResolve<IWindowNavigationService>(out _));
        }

        [Test]
        public void UIWidgetsDiExtensions_BindUIWidgets_RegistersServices()
        {
            var container = new DiContainer();
            var catalog = new InMemoryWindowCatalog();
            container.BindUIWidgets(catalog);

            var service = container.Resolve<IWindowService>();
            var nav = container.Resolve<IWindowNavigationService>();
            var provider = container.Resolve<IWidgetServiceProvider>();

            Assert.NotNull(service);
            Assert.NotNull(nav);
            Assert.NotNull(provider);

            nav.Dispose();
            service.Dispose();
        }

        [Test]
        public void WindowEventBusObserver_PublishesLifecycleAndFocusEvents()
        {
            var catalog = new InMemoryWindowCatalog();
            using var service = new WindowService(catalog);
            var publisher = new FakeEventBusPublisher();
            using var observer = new WindowEventBusObserver(service, publisher);

            var go = new GameObject("Dummy", typeof(RectTransform), typeof(DummyScreen));
            try
            {
                var screen = go.GetComponent<DummyScreen>();
                observer.OnScreenCreated(screen);
                observer.OnScreenFocusChanged(screen, FocusState.Focused);

                Assert.AreEqual(1, publisher.CreatedCount);
                Assert.AreEqual(1, publisher.FocusCount);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void UrpCameraStackAdapter_HandlesNullCameraAndDisposeSafely()
        {
            using var adapter = new UrpCameraStackAdapter();
            var go = new GameObject("OverlayScreen", typeof(RectTransform), typeof(Canvas), typeof(DummyScreen));
            try
            {
                var screen = go.GetComponent<DummyScreen>();
                adapter.OnScreenCreated(screen);
                adapter.OnScreenShowBegin(screen);
                adapter.OnScreenHidden(screen);
                adapter.OnScreenDestroyed(screen);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
#endif
