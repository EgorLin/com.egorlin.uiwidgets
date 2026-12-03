using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using EgorLin.UIWidgets.Core;
using EgorLin.UIWidgets.Core.Layouts;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace EgorLin.UIWidgets.Tests.PlayMode
{
    public class WindowServicePlayModeTests
    {
        private sealed class TestScreen : UIScreen
        {
            public readonly List<string> Events = new List<string>();

            protected override UniTask OnInitAsync(IWidgetServiceProvider services, CancellationToken ct)
            {
                Events.Add("OnInitAsync");
                return UniTask.CompletedTask;
            }

            protected override void OnShowBegin() => Events.Add("OnShowBegin");
            protected override void OnShowEnd() => Events.Add("OnShowEnd");
            protected override void OnHideBegin() => Events.Add("OnHideBegin");
            protected override void OnHideEnd() => Events.Add("OnHideEnd");
            protected override void OnPoolGet() => Events.Add("OnPoolGet");
            protected override void OnPoolReturn() => Events.Add("OnPoolReturn");
            protected override void OnDeInit() => Events.Add("OnDeInit");
        }

        private sealed class ArgsResultScreen : UIScreen<int>, IWindowArgs<string>
        {
            public string ReceivedArgs { get; private set; }
            public void SetArgs(string args) => ReceivedArgs = args;
            public void CompleteWith(int value) => SetResult(value);
        }

        private sealed class LayerScreenA : UIScreen { }
        private sealed class LayerScreenB : UIScreen { }
        private sealed class LayerScreenC : UIScreen { }

        private sealed class TestLayoutScreen : LayoutScreen { }
        private sealed class TestSlotWidget : UIWidget { }
        private sealed class TestSubWidget : UIWidget { }

        private sealed class FakeTransition : IWidgetTransition
        {
            public UniTaskCompletionSource ShowTcs;
            public UniTaskCompletionSource HideTcs;
            public bool ShowCancelled;

            public async UniTask PlayShowAsync(CancellationToken ct)
            {
                ShowTcs = new UniTaskCompletionSource();
                using (ct.Register(() =>
                {
                    ShowCancelled = true;
                    ShowTcs.TrySetCanceled();
                }))
                {
                    await ShowTcs.Task;
                }
            }

            public async UniTask PlayHideAsync(CancellationToken ct)
            {
                HideTcs = new UniTaskCompletionSource();
                using (ct.Register(() => HideTcs.TrySetCanceled()))
                {
                    await HideTcs.Task;
                }
            }

            public void SetShownImmediate() { }
            public void SetHiddenImmediate() { }
        }

        private sealed class TransitionModule : WidgetModule, IWidgetTransition
        {
            public readonly FakeTransition Inner = new FakeTransition();
            public UniTask PlayShowAsync(CancellationToken ct) => Inner.PlayShowAsync(ct);
            public UniTask PlayHideAsync(CancellationToken ct) => Inner.PlayHideAsync(ct);
            public void SetShownImmediate() => Inner.SetShownImmediate();
            public void SetHiddenImmediate() => Inner.SetHiddenImmediate();
        }

        private sealed class RecordingScreenModule : ScreenModule
        {
            public string ResolvedDependency { get; private set; }
            public int FocusGainedCount;
            public int FocusLostCount;
            public int ShowBeginCount;
            public int HideEndCount;

            protected override void OnBind()
            {
                Services.TryResolve<string>(out var value);
                ResolvedDependency = value;
            }

            public override void OnShowBegin() => ShowBeginCount++;
            public override void OnHideEnd() => HideEndCount++;
            public override void OnFocusGained() => FocusGainedCount++;
            public override void OnFocusLost() => FocusLostCount++;
        }

        private sealed class DictionaryServiceProvider : IWidgetServiceProvider
        {
            private readonly Dictionary<Type, object> _services = new Dictionary<Type, object>();

            public DictionaryServiceProvider Register<T>(T instance)
            {
                _services[typeof(T)] = instance;
                return this;
            }

            public T Resolve<T>()
            {
                return _services.TryGetValue(typeof(T), out var obj)
                    ? (T)obj
                    : throw new InvalidOperationException($"Missing service {typeof(T).Name}");
            }

            public bool TryResolve<T>(out T service)
            {
                if (_services.TryGetValue(typeof(T), out var obj) && obj is T typed)
                {
                    service = typed;
                    return true;
                }

                service = default;
                return false;
            }
        }

        private static T CreatePrefab<T>(string name, bool withCanvas = true) where T : Component
        {
            var go = withCanvas
                ? new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(T))
                : new GameObject(name, typeof(RectTransform), typeof(T));
            go.SetActive(false);
            return go.GetComponent<T>();
        }

        [UnityTest]
        public IEnumerator ShowAsync_And_HideAsync_LifecycleOrder_And_SingleInstance() => UniTask.ToCoroutine(async () =>
        {
            var prefab = CreatePrefab<TestScreen>("TestScreenPrefab");
            var catalog = new InMemoryWindowCatalog().Register(prefab);
            using var service = new WindowService(catalog);

            try
            {
                var handle1 = await service.ShowAsync<TestScreen>();
                var handle2 = await service.ShowAsync<TestScreen>();

                Assert.IsTrue(handle1.IsValid);
                Assert.AreSame(handle1.Screen, handle2.Screen);
                Assert.AreEqual(WidgetState.Shown, handle1.Screen.State);
                CollectionAssert.AreEqual(new[] { "OnPoolGet", "OnInitAsync", "OnShowBegin", "OnShowEnd" }, handle1.Screen.Events);

                await handle1.HideAsync();
                Assert.IsFalse(handle1.IsValid);
                Assert.AreEqual(0, service.OpenedScreens.Count);
            }
            finally
            {
                UnityEngine.Object.Destroy(prefab.gameObject);
            }
        });

        [UnityTest]
        public IEnumerator ShowAsync_WithArgs_And_ShowForResultAsync_ReturnsResult_AndCancelsWhenHidden() => UniTask.ToCoroutine(async () =>
        {
            var prefab = CreatePrefab<ArgsResultScreen>("ArgsResultPrefab");
            var catalog = new InMemoryWindowCatalog().Register(prefab);
            using var service = new WindowService(catalog);

            try
            {
                var resultTask = service.ShowForResultAsync<ArgsResultScreen, string, int>("hello");
                await UniTask.Yield();

                Assert.IsTrue(service.TryGetOpened<ArgsResultScreen>(out var opened));
                Assert.AreEqual("hello", opened.ReceivedArgs);
                opened.CompleteWith(42);

                var result = await resultTask;
                Assert.AreEqual(42, result);
                Assert.AreEqual(0, service.OpenedScreens.Count);

                // Verify result cancels if hidden before SetResult
                var cancelledTask = service.ShowForResultAsync<ArgsResultScreen, string, int>("world");
                await UniTask.Yield();
                Assert.IsTrue(service.TryGetOpened<ArgsResultScreen>(out var opened2));
                await service.HideAsync(opened2);

                var threwCancelled = false;
                try
                {
                    await cancelledTask;
                }
                catch (OperationCanceledException)
                {
                    threwCancelled = true;
                }

                Assert.IsTrue(threwCancelled);
            }
            finally
            {
                UnityEngine.Object.Destroy(prefab.gameObject);
            }
        });

        [UnityTest]
        public IEnumerator ShowAsync_CancelledByHideAsync_SingleFlightTransition() => UniTask.ToCoroutine(async () =>
        {
            var prefab = CreatePrefab<TestScreen>("TransitionPrefab");
            var module = new TransitionModule();
            prefab.SetModulesForTests(module);

            var catalog = new InMemoryWindowCatalog().Register(prefab);
            using var service = new WindowService(catalog);

            try
            {
                var showTask = service.ShowAsync<TestScreen>();
                await UniTask.Yield();

                Assert.IsTrue(service.TryGetOpened<TestScreen>(out var screen));
                Assert.AreEqual(WidgetState.Showing, screen.State);

                var liveModule = screen.GetModule<TransitionModule>();
                var hideTask = service.HideAsync(screen);
                await UniTask.Yield();

                Assert.IsTrue(liveModule.Inner.ShowCancelled);
                Assert.AreEqual(WidgetState.Hiding, screen.State);

                liveModule.Inner.HideTcs.TrySetResult();
                await hideTask;
                await showTask;

                Assert.AreEqual(0, service.OpenedScreens.Count);
            }
            finally
            {
                UnityEngine.Object.Destroy(prefab.gameObject);
            }
        });

        [UnityTest]
        public IEnumerator FullCoverage_DisablesRenderBeneath_InDescendingOrder() => UniTask.ToCoroutine(async () =>
        {
            var prefabA = CreatePrefab<LayerScreenA>("ScreenA");
            var prefsA = WindowPreferences.Default;
            prefsA.Layer = 0;
            prefsA.FullCoverage = true;
            prefabA.SetPreferencesForTests(prefsA);

            var prefabB = CreatePrefab<LayerScreenB>("ScreenB");
            var prefsB = WindowPreferences.Default;
            prefsB.Layer = 1;
            prefsB.FullCoverage = false;
            prefabB.SetPreferencesForTests(prefsB);

            var prefabC = CreatePrefab<LayerScreenC>("ScreenC");
            var prefsC = WindowPreferences.Default;
            prefsC.Layer = 2;
            prefsC.FullCoverage = true;
            prefabC.SetPreferencesForTests(prefsC);

            var catalog = new InMemoryWindowCatalog()
                .Register(prefabA)
                .Register(prefabB)
                .Register(prefabC);
            using var service = new WindowService(catalog);

            try
            {
                var hA = await service.ShowAsync<LayerScreenA>();
                var hB = await service.ShowAsync<LayerScreenB>();
                var hC = await service.ShowAsync<LayerScreenC>();

                Assert.IsFalse(hA.Screen.IsRendered);
                Assert.IsFalse(hB.Screen.IsRendered);
                Assert.IsTrue(hC.Screen.IsRendered);

                await hC.HideAsync();
                Assert.IsTrue(hA.Screen.IsRendered);
                Assert.IsTrue(hB.Screen.IsRendered);
            }
            finally
            {
                UnityEngine.Object.Destroy(prefabA.gameObject);
                UnityEngine.Object.Destroy(prefabB.gameObject);
                UnityEngine.Object.Destroy(prefabC.gameObject);
            }
        });

        [UnityTest]
        public IEnumerator LayoutScreen_ZeroSlots_DoesNotHang_And_ResolvesSlotsByTypeIntAndName() => UniTask.ToCoroutine(async () =>
        {
            var emptyLayoutGo = new GameObject("EmptyLayout", typeof(RectTransform), typeof(Canvas), typeof(UILayout));
            emptyLayoutGo.SetActive(false);
            var emptyLayout = emptyLayoutGo.GetComponent<UILayout>();

            var slotLayoutGo = new GameObject("SlotLayout", typeof(RectTransform), typeof(Canvas), typeof(UILayout));
            slotLayoutGo.SetActive(false);
            var slotGo = new GameObject("NamedSlot", typeof(RectTransform), typeof(UILayoutSlot));
            slotGo.transform.SetParent(slotLayoutGo.transform, false);
            var slot = slotGo.GetComponent<UILayoutSlot>();
            slot.ConfigureForTests(7, "Header");
            var slotLayout = slotLayoutGo.GetComponent<UILayout>();

            var widgetPrefab = CreatePrefab<TestSlotWidget>("SlotWidget", withCanvas: false);

            var emptyScreenPrefab = CreatePrefab<TestLayoutScreen>("EmptyLayoutScreen", withCanvas: false);
            emptyScreenPrefab.SetLayoutsForTests(new LayoutScreen.LayoutEntry
            {
                Layout = AssetRef<UILayout>.FromDirect(emptyLayout),
                Bindings = Array.Empty<LayoutScreen.SlotBinding>()
            });

            var fullScreenPrefab = CreatePrefab<TestLayoutScreen>("FullLayoutScreen", withCanvas: false);
            var fullPrefs = WindowPreferences.Default;
            fullPrefs.SingleInstance = false;
            fullScreenPrefab.SetPreferencesForTests(fullPrefs);
            fullScreenPrefab.SetLayoutsForTests(new LayoutScreen.LayoutEntry
            {
                Layout = AssetRef<UILayout>.FromDirect(slotLayout),
                Bindings = new[]
                {
                    new LayoutScreen.SlotBinding
                    {
                        SlotId = 7,
                        SlotName = "Header",
                        Widget = AssetRef<UIWidget>.FromDirect(widgetPrefab)
                    }
                }
            });

            var catalog = new InMemoryWindowCatalog().Register(emptyScreenPrefab);
            using var service = new WindowService(catalog);

            try
            {
                var emptyHandle = await service.ShowAsync<TestLayoutScreen>();
                Assert.AreEqual(WidgetState.Shown, emptyHandle.Screen.State);
                await emptyHandle.HideAsync();

                catalog.Register(fullScreenPrefab);
                var fullHandle = await service.ShowAsync<TestLayoutScreen>();
                Assert.IsTrue(fullHandle.Screen.TryGetSlot<TestSlotWidget>(out var byType));
                Assert.IsTrue(fullHandle.Screen.TryGetSlot<TestSlotWidget>(7, out var byId));
                Assert.IsTrue(fullHandle.Screen.TryGetSlot<TestSlotWidget>("Header", out var byName));
                Assert.AreSame(byType, byId);
                Assert.AreSame(byType, byName);
            }
            finally
            {
                UnityEngine.Object.Destroy(emptyLayoutGo);
                UnityEngine.Object.Destroy(slotLayoutGo);
                UnityEngine.Object.Destroy(widgetPrefab.gameObject);
                UnityEngine.Object.Destroy(emptyScreenPrefab.gameObject);
                UnityEngine.Object.Destroy(fullScreenPrefab.gameObject);
            }
        });

        [UnityTest]
        public IEnumerator ScreenModules_ReceiveLifecycleFocusAndServices() => UniTask.ToCoroutine(async () =>
        {
            var prefab = CreatePrefab<TestScreen>("ModuleScreen");
            prefab.SetModulesForTests(new RecordingScreenModule());

            var catalog = new InMemoryWindowCatalog().Register(prefab);
            var services = new DictionaryServiceProvider().Register("InjectedValue");
            using var service = new WindowService(catalog, serviceProvider: services);

            try
            {
                var handle = await service.ShowAsync<TestScreen>();
                var module = handle.Screen.GetModule<RecordingScreenModule>();

                Assert.NotNull(module);
                Assert.AreEqual("InjectedValue", module.ResolvedDependency);
                Assert.AreEqual(1, module.ShowBeginCount);
                Assert.AreEqual(1, module.FocusGainedCount);

                await handle.HideAsync();
                Assert.AreEqual(1, module.HideEndCount);
                Assert.AreEqual(1, module.FocusLostCount);
            }
            finally
            {
                UnityEngine.Object.Destroy(prefab.gameObject);
            }
        });

        [UnityTest]
        public IEnumerator WindowNavigationService_AutoTracksHistory_And_TryPopAsyncHidesTop() => UniTask.ToCoroutine(async () =>
        {
            var prefab = CreatePrefab<TestScreen>("NavScreen");
            var catalog = new InMemoryWindowCatalog().Register(prefab);
            using var service = new WindowService(catalog);
            using var nav = new WindowNavigationService(service);

            try
            {
                await service.ShowAsync<TestScreen>(new ShowOptions { AddToHistory = true });
                Assert.AreEqual(1, nav.Depth);

                var popped = await nav.TryPopAsync();
                Assert.IsTrue(popped);
                Assert.AreEqual(0, nav.Depth);
                Assert.AreEqual(0, service.OpenedScreens.Count);
            }
            finally
            {
                UnityEngine.Object.Destroy(prefab.gameObject);
            }
        });

        [UnityTest]
        public IEnumerator UIWidget_SetInvisibleHierarchy_HidesNestedSubWidgetsRecursively() => UniTask.ToCoroutine(async () =>
        {
            var root = CreatePrefab<TestSubWidget>("Root", withCanvas: false);
            var child = CreatePrefab<TestSubWidget>("Child", withCanvas: false);
            var grandChild = CreatePrefab<TestSubWidget>("GrandChild", withCanvas: false);

            root.gameObject.SetActive(true);
            child.gameObject.SetActive(true);
            grandChild.gameObject.SetActive(true);

            root.RegisterSubWidget(child);
            child.RegisterSubWidget(grandChild);

            try
            {
                root.SetInvisibleHierarchy();
                Assert.IsFalse(root.gameObject.activeSelf);
                Assert.IsFalse(child.gameObject.activeSelf);
                Assert.IsFalse(grandChild.gameObject.activeSelf);

                root.SetVisibleHierarchy();
                Assert.IsTrue(root.gameObject.activeSelf);
                Assert.IsTrue(child.gameObject.activeSelf);
                Assert.IsTrue(grandChild.gameObject.activeSelf);
            }
            finally
            {
                UnityEngine.Object.Destroy(root.gameObject);
                UnityEngine.Object.Destroy(child.gameObject);
                UnityEngine.Object.Destroy(grandChild.gameObject);
            }

            await UniTask.CompletedTask;
        });
    }
}
