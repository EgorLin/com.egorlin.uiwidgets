using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using EgorLin.UIWidgets.Components;
using EgorLin.UIWidgets.Core;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace EgorLin.UIWidgets.Tests.PlayMode
{
    public class ComponentsPlayModeTests
    {
        private sealed class RecordingTextModule : TextModule
        {
            public int TextChangedCount;
            public int ValueChangedCount;
            public override void OnTextChanged(string text) => TextChangedCount++;
            public override void OnValueChanged(double value) => ValueChangedCount++;
        }

        private sealed class RecordingButtonModule : ButtonModule
        {
            public int ClickCount;
            public int InteractableChanges;
            public bool LastInteractable;

            public override void OnClick() => ClickCount++;
            public override void OnInteractableChanged(bool interactable)
            {
                InteractableChanges++;
                LastInteractable = interactable;
            }
        }

        private sealed class RecordingWidgetModule : WidgetModule
        {
            public int InteractableChanges;
            public bool LastInteractable;

            public override void OnInteractableChanged(bool interactable)
            {
                InteractableChanges++;
                LastInteractable = interactable;
            }
        }

        private sealed class TestListItem : UIWidget
        {
            public int Value;
        }

        private sealed class TestListWidget : ListWidget<TestListItem> { }

        private sealed class TestVirtualizedListWidget : VirtualizedListWidget<TestListItem> { }

        private sealed class AsyncCancelTransition : WidgetModule, IWidgetTransition
        {
            public UniTaskCompletionSource HideTcs;

            public UniTask PlayShowAsync(CancellationToken ct) => UniTask.CompletedTask;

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

        private sealed class DelayedSpriteLoader : IResourceLoader
        {
            public readonly Dictionary<string, UniTaskCompletionSource<Sprite>> Pending =
                new Dictionary<string, UniTaskCompletionSource<Sprite>>();

            public async UniTask<ResourceHandle<T>> LoadAsync<T>(AssetRef<T> assetRef, CancellationToken ct = default)
                where T : UnityEngine.Object
            {
                if (assetRef.IsDirect)
                {
                    return new ResourceHandle<T>(assetRef.DirectRef);
                }

                var tcs = new UniTaskCompletionSource<Sprite>();
                Pending[assetRef.AddressableKey] = tcs;

                using (ct.Register(() => tcs.TrySetCanceled()))
                {
                    var sprite = await tcs.Task;
                    return new ResourceHandle<T>(sprite as T);
                }
            }

            public bool TryGetLoaded<T>(AssetRef<T> assetRef, out ResourceHandle<T> handle) where T : UnityEngine.Object
            {
                handle = default;
                return false;
            }

            public void Dispose() { }
        }

        private sealed class DictionaryServiceProvider : IWidgetServiceProvider
        {
            private readonly Dictionary<Type, object> _map = new Dictionary<Type, object>();
            public DictionaryServiceProvider Register<T>(T value) { _map[typeof(T)] = value; return this; }
            public T Resolve<T>() => (T)_map[typeof(T)];
            public bool TryResolve<T>(out T service)
            {
                if (_map.TryGetValue(typeof(T), out var obj) && obj is T typed)
                {
                    service = typed;
                    return true;
                }

                service = default;
                return false;
            }
        }

        [UnityTest]
        public IEnumerator TextWidget_CachesValues_AndSupportsSpanAndNumericFormatting() => UniTask.ToCoroutine(async () =>
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(TextWidget));
            var widget = go.GetComponent<TextWidget>();
            var module = new RecordingTextModule();
            widget.SetModulesForTests(module);

            try
            {
                await widget.InitializeAsync(NullWidgetServiceProvider.Instance, null, null, CancellationToken.None);

                widget.SetText("Hello");
                widget.SetText("Hello");
                Assert.AreEqual(1, module.TextChangedCount);
                Assert.AreEqual("Hello", widget.Text.text);

                widget.SetValue(1234L);
                widget.SetValue(1234L);
                Assert.AreEqual(1, module.ValueChangedCount);

                widget.SetText("SpanText".AsSpan());
                Assert.AreEqual("SpanText", widget.Text.text);
            }
            finally
            {
                UnityEngine.Object.Destroy(go);
            }
        });

        [UnityTest]
        public IEnumerator ButtonWidget_ClearListeners_PreservesModuleHooks_AndRespectsInteractableGuard() => UniTask.ToCoroutine(async () =>
        {
            var go = new GameObject("Btn", typeof(RectTransform), typeof(Button), typeof(ButtonWidget));
            var widget = go.GetComponent<ButtonWidget>();
            var module = new RecordingButtonModule();
            widget.SetModulesForTests(module);

            var guard = new InteractableGuard();
            var services = new DictionaryServiceProvider().Register<IInteractableGuard>(guard);

            try
            {
                await widget.InitializeAsync(services, null, null, CancellationToken.None);

                var userClicks = 0;
                widget.Subscribe(() => userClicks++);
                widget.Button.onClick.Invoke();
                Assert.AreEqual(1, userClicks);
                Assert.AreEqual(1, module.ClickCount);

                widget.ClearListeners();
                widget.Button.onClick.Invoke();
                Assert.AreEqual(1, userClicks);
                Assert.AreEqual(2, module.ClickCount);

                guard.LockAll();
                widget.Button.onClick.Invoke();
                Assert.AreEqual(2, module.ClickCount);

                guard.AllowOnly(widget);
                widget.Button.onClick.Invoke();
                Assert.AreEqual(3, module.ClickCount);

                widget.Interactable = false;
                Assert.AreEqual(1, module.InteractableChanges);
                Assert.IsFalse(module.LastInteractable);
            }
            finally
            {
                UnityEngine.Object.Destroy(go);
            }
        });

        [UnityTest]
        public IEnumerator ButtonWidget_OnClickAsync_CompletesOnClick_AndCancelsOnHide() => UniTask.ToCoroutine(async () =>
        {
            var go = new GameObject("BtnAsync", typeof(RectTransform), typeof(Button), typeof(ButtonWidget));
            var widget = go.GetComponent<ButtonWidget>();

            try
            {
                await widget.ShowAsync();

                var clickTask = widget.OnClickAsync();
                widget.Button.onClick.Invoke();
                await clickTask;

                var hideCancelTask = widget.OnClickAsync();
                await widget.HideAsync();

                var cancelled = false;
                try
                {
                    await hideCancelTask;
                }
                catch (OperationCanceledException)
                {
                    cancelled = true;
                }

                Assert.IsTrue(cancelled);
            }
            finally
            {
                UnityEngine.Object.Destroy(go);
            }
        });

        [UnityTest]
        public IEnumerator ImageWidget_SetSprite_And_SetSpriteAsync_CancelsSupersededLoad() => UniTask.ToCoroutine(async () =>
        {
            var texA = new Texture2D(2, 2);
            var texB = new Texture2D(2, 2);
            var spriteA = Sprite.Create(texA, new Rect(0, 0, 2, 2), Vector2.zero);
            var spriteB = Sprite.Create(texB, new Rect(0, 0, 2, 2), Vector2.zero);

            var go = new GameObject("Img", typeof(RectTransform), typeof(Image), typeof(ImageWidget));
            var widget = go.GetComponent<ImageWidget>();
            var loader = new DelayedSpriteLoader();

            try
            {
                await widget.InitializeAsync(NullWidgetServiceProvider.Instance, loader, null, CancellationToken.None);

                var loadA = widget.SetSpriteAsync(AssetRef<Sprite>.FromKey("keyA"));
                var loadB = widget.SetSpriteAsync(AssetRef<Sprite>.FromKey("keyB"));

                loader.Pending["keyB"].TrySetResult(spriteB);
                await loadB;

                var canceledA = false;
                try
                {
                    await loadA;
                }
                catch (OperationCanceledException)
                {
                    canceledA = true;
                }

                Assert.IsTrue(canceledA);
                Assert.AreSame(spriteB, widget.Image.sprite);
            }
            finally
            {
                UnityEngine.Object.Destroy(go);
                UnityEngine.Object.Destroy(spriteA);
                UnityEngine.Object.Destroy(spriteB);
                UnityEngine.Object.Destroy(texA);
                UnityEngine.Object.Destroy(texB);
            }
        });

        [UnityTest]
        public IEnumerator ListWidget_Prewarm_SetItemsShrinkAndGrow_AndRemoveExactInstance() => UniTask.ToCoroutine(async () =>
        {
            var itemPrefabGo = new GameObject("ItemPrefab", typeof(RectTransform), typeof(TestListItem));
            itemPrefabGo.SetActive(false);
            var itemPrefab = itemPrefabGo.GetComponent<TestListItem>();

            var listGo = new GameObject("List", typeof(RectTransform), typeof(TestListWidget));
            var list = listGo.GetComponent<TestListWidget>();
            using var pool = new ComponentPool(dontDestroyOnLoad: false);
            list.ConfigureForTests(itemPrefab, list.RectTransform, pool);

            try
            {
                list.Prewarm(5);
                Assert.AreEqual(5, pool.GetPooledCount(itemPrefab));

                list.SetItems(new[] { 10, 20, 30, 40 }, (item, data, _) => item.Value = data);
                Assert.AreEqual(4, list.Count);
                Assert.AreEqual(1, pool.GetPooledCount(itemPrefab));

                list.SetItems(new[] { 1, 2 }, (item, data, _) => item.Value = data);
                Assert.AreEqual(2, list.Count);
                Assert.AreEqual(1, list.Items[0].Value);
                Assert.AreEqual(2, list.Items[1].Value);
                Assert.AreEqual(3, pool.GetPooledCount(itemPrefab));
            }
            finally
            {
                UnityEngine.Object.Destroy(listGo);
                UnityEngine.Object.Destroy(itemPrefabGo);
            }

            await UniTask.CompletedTask;
        });

        [UnityTest]
        public IEnumerator KeyedList_AddUpdateSync_And_ReAddDuringRemoveAsync_NoCollision() => UniTask.ToCoroutine(async () =>
        {
            var itemPrefabGo = new GameObject("KeyedItemPrefab", typeof(RectTransform), typeof(TestListItem));
            itemPrefabGo.SetActive(false);
            var itemPrefab = itemPrefabGo.GetComponent<TestListItem>();
            itemPrefab.SetModulesForTests(new AsyncCancelTransition());

            var listGo = new GameObject("KeyedList", typeof(RectTransform), typeof(TestListWidget));
            var list = listGo.GetComponent<TestListWidget>();
            using var pool = new ComponentPool(dontDestroyOnLoad: false);
            list.ConfigureForTests(itemPrefab, list.RectTransform, pool);

            try
            {
                using var keyed = list.AsKeyed<int>();
                var first = keyed.Add(7);
                first.Value = 100;
                await first.ShowAsync();

                Assert.IsTrue(keyed.Update(7, 250, static (item, val) => item.Value = val));
                Assert.AreEqual(250, first.Value);

                // Start animated removal of key 7, then immediately re-add key 7 while first is hiding!
                var removeTask = keyed.RemoveAsync(7);
                await UniTask.Yield();

                Assert.IsFalse(keyed.Contains(7));
                var second = keyed.Add(7);
                second.Value = 999;
                Assert.AreNotSame(first, second);

                first.GetModule<AsyncCancelTransition>().HideTcs.TrySetResult();
                await removeTask;

                Assert.IsTrue(keyed.TryGet(7, out var current));
                Assert.AreSame(second, current);
                Assert.AreEqual(1, list.Count);
            }
            finally
            {
                UnityEngine.Object.Destroy(listGo);
                UnityEngine.Object.Destroy(itemPrefabGo);
            }
        });

        [UnityTest]
        public IEnumerator ToggleProgressInputDropdown_InteractableNotifiesModules_AndSignalsFire() => UniTask.ToCoroutine(async () =>
        {
            var toggleGo = new GameObject("Toggle", typeof(RectTransform), typeof(Toggle), typeof(ToggleWidget));
            var progressGo = new GameObject("Progress", typeof(RectTransform), typeof(Slider), typeof(ProgressWidget));
            var inputGo = new GameObject("Input", typeof(RectTransform), typeof(TMP_InputField), typeof(InputFieldWidget));
            var dropdownGo = new GameObject("Dropdown", typeof(RectTransform), typeof(TMP_Dropdown), typeof(DropdownWidget));

            var toggle = toggleGo.GetComponent<ToggleWidget>();
            var progress = progressGo.GetComponent<ProgressWidget>();
            var input = inputGo.GetComponent<InputFieldWidget>();
            var dropdown = dropdownGo.GetComponent<DropdownWidget>();

            var mToggle = new RecordingWidgetModule();
            var mProgress = new RecordingWidgetModule();
            var mInput = new RecordingWidgetModule();
            var mDropdown = new RecordingWidgetModule();

            toggle.SetModulesForTests(mToggle);
            progress.SetModulesForTests(mProgress);
            input.SetModulesForTests(mInput);
            dropdown.SetModulesForTests(mDropdown);

            try
            {
                await UniTask.WhenAll(
                    toggle.InitializeAsync(NullWidgetServiceProvider.Instance, null, null, CancellationToken.None),
                    progress.InitializeAsync(NullWidgetServiceProvider.Instance, null, null, CancellationToken.None),
                    input.InitializeAsync(NullWidgetServiceProvider.Instance, null, null, CancellationToken.None),
                    dropdown.InitializeAsync(NullWidgetServiceProvider.Instance, null, null, CancellationToken.None));

                toggle.Interactable = false;
                progress.Interactable = false;
                input.Interactable = false;
                dropdown.Interactable = false;

                Assert.AreEqual(1, mToggle.InteractableChanges);
                Assert.AreEqual(1, mProgress.InteractableChanges);
                Assert.AreEqual(1, mInput.InteractableChanges);
                Assert.AreEqual(1, mDropdown.InteractableChanges);

                var toggleVal = false;
                toggle.Subscribe(v => toggleVal = v);
                toggle.SetIsOn(true);
                Assert.IsTrue(toggleVal);

                var progressVal = 0f;
                progress.Subscribe(v => progressVal = v);
                progress.SetValue(0.75f);
                Assert.AreEqual(0.75f, progressVal, 0.001f);

                dropdown.SetOptions(new[] { "A", "B", "C" });
                var ddVal = -1;
                dropdown.Subscribe(v => ddVal = v);
                dropdown.SetValue(2);
                Assert.AreEqual(2, ddVal);
            }
            finally
            {
                UnityEngine.Object.Destroy(toggleGo);
                UnityEngine.Object.Destroy(progressGo);
                UnityEngine.Object.Destroy(inputGo);
                UnityEngine.Object.Destroy(dropdownGo);
            }
        });

        [UnityTest]
        public IEnumerator VirtualizedListWidget_SpawnsOnlyVisibleRange_AndRecyclesOnScroll() => UniTask.ToCoroutine(async () =>
        {
            var itemPrefabGo = new GameObject("VirtItem", typeof(RectTransform), typeof(TestListItem));
            itemPrefabGo.SetActive(false);
            var itemPrefab = itemPrefabGo.GetComponent<TestListItem>();

            var scrollGo = new GameObject("Scroll", typeof(RectTransform), typeof(ScrollRect), typeof(TestVirtualizedListWidget));
            var scrollRect = scrollGo.GetComponent<ScrollRect>();
            scrollRect.GetComponent<RectTransform>().sizeDelta = new Vector2(300f, 200f);

            var contentGo = new GameObject("Content", typeof(RectTransform));
            contentGo.transform.SetParent(scrollGo.transform, false);
            scrollRect.content = contentGo.GetComponent<RectTransform>();
            scrollRect.viewport = scrollGo.GetComponent<RectTransform>();

            var virt = scrollGo.GetComponent<TestVirtualizedListWidget>();
            using var pool = new ComponentPool(dontDestroyOnLoad: false);
            virt.ConfigureForTests(scrollRect, itemPrefab, ScrollDirection.Vertical, 50f, 0f, bufferCount: 0, pool: pool);

            try
            {
                virt.SetItemCount(100, (item, index) => item.Value = index);
                Assert.LessOrEqual(virt.VisibleItemCount, 6);
                Assert.Greater(virt.VisibleItemCount, 0);

                scrollRect.content.anchoredPosition = new Vector2(0f, 1000f);
                virt.RefreshVisible();
                Assert.LessOrEqual(virt.VisibleItemCount, 6);
                Assert.IsFalse(virt.TryGetVisibleItem(0, out _));
                Assert.IsTrue(virt.TryGetVisibleItem(20, out _));

                virt.Clear();
                Assert.Greater(pool.TotalPooledCount, 0);
            }
            finally
            {
                UnityEngine.Object.Destroy(scrollGo);
                UnityEngine.Object.Destroy(itemPrefabGo);
            }

            await UniTask.CompletedTask;
        });

        [UnityTest]
        public IEnumerator UIWidget_InitializesNestedChildListWidget_AndOnDestroySpawnsNoFallbackPool() => UniTask.ToCoroutine(async () =>
        {
            var parentGo = new GameObject("Parent", typeof(RectTransform), typeof(UIWidget));
            var childGo = new GameObject("ChildList", typeof(RectTransform), typeof(ListWidget));
            childGo.transform.SetParent(parentGo.transform, false);

            var parent = parentGo.GetComponent<UIWidget>();
            var childList = childGo.GetComponent<ListWidget>();
            using var pool = new ComponentPool(dontDestroyOnLoad: false);
            var services = new DictionaryServiceProvider().Register("marker");

            await parent.InitializeAsync(services, null, pool, CancellationToken.None);

            Assert.IsTrue(childList.IsInitialized);
            Assert.AreEqual(1, parent.SubWidgets.Count);
            Assert.AreSame(childList, parent.SubWidgets[0]);

            UnityEngine.Object.Destroy(parentGo);
            await UniTask.Yield();

            Assert.IsNull(GameObject.Find("[UIWidgets Pool]"));
        });

        [UnityTest]
        public IEnumerator UIWidget_ShowAsync_PropagatesToVisibleChildren_ButSkipsHiddenByDefault() => UniTask.ToCoroutine(async () =>
        {
            var parentGo = new GameObject("Parent", typeof(RectTransform), typeof(UIWidget));
            var visibleChildGo = new GameObject("VisibleChild", typeof(RectTransform), typeof(UIWidget));
            var hiddenChildGo = new GameObject("HiddenChild", typeof(RectTransform), typeof(UIWidget));
            visibleChildGo.transform.SetParent(parentGo.transform, false);
            hiddenChildGo.transform.SetParent(parentGo.transform, false);

            var parent = parentGo.GetComponent<UIWidget>();
            var visibleChild = visibleChildGo.GetComponent<UIWidget>();
            var hiddenChild = hiddenChildGo.GetComponent<UIWidget>();
            hiddenChild.SetHiddenByDefaultForTests(true);

            var visibleMod = new RecordingWidgetModule();
            var hiddenMod = new RecordingWidgetModule();
            visibleChild.SetModulesForTests(visibleMod);
            hiddenChild.SetModulesForTests(hiddenMod);

            try
            {
                await parent.InitializeAsync(NullWidgetServiceProvider.Instance, null, null, CancellationToken.None);
                Assert.IsFalse(hiddenChildGo.activeSelf);

                await parent.ShowAsync(immediate: true);
                Assert.AreEqual(WidgetState.Shown, visibleChild.State);
                Assert.IsTrue(visibleChildGo.activeSelf);
                Assert.AreEqual(WidgetState.Hidden, hiddenChild.State);
                Assert.IsFalse(hiddenChildGo.activeSelf);

                await parent.HideAsync(immediate: true);
                Assert.AreEqual(WidgetState.Hidden, visibleChild.State);
                Assert.IsFalse(visibleChildGo.activeSelf);
            }
            finally
            {
                UnityEngine.Object.Destroy(parentGo);
            }
        });
    }
}
