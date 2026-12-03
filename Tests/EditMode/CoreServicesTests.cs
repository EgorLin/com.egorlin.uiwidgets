using System;
using EgorLin.UIWidgets.Core;
using EgorLin.UIWidgets.Core.Layouts;
using NUnit.Framework;
using UnityEngine;

namespace EgorLin.UIWidgets.Tests.EditMode
{
    public class CoreServicesTests
    {
        private sealed class DummyWidget : UIWidget { }

        [Test]
        public void WindowSystemConfig_SortingOrder_IsMonotonicAndNonOverlapping()
        {
            var config = WindowSystemConfig.CreateDefaultRuntime();
            try
            {
                var l0A = config.GetSortingOrder(0, 0);
                var l0B = config.GetSortingOrder(0, 1);
                var l1A = config.GetSortingOrder(1, 0);

                Assert.Greater(l0B, l0A);
                Assert.Greater(l1A, l0B);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void UISignal_SubscribeInvokeUnsubscribe_SafeDuringInvoke()
        {
            var signal = new UISignal();
            var calls = 0;
            IDisposable sub1 = null;
            IDisposable sub2 = null;

            sub1 = signal.Subscribe(() =>
            {
                calls++;
                sub2?.Dispose();
            });
            sub2 = signal.Subscribe(() => calls += 100);

            signal.Invoke();
            Assert.AreEqual(1, calls);
            Assert.AreEqual(1, signal.Count);

            sub1.Dispose();
            sub1.Dispose();
            Assert.AreEqual(0, signal.Count);
        }

        [Test]
        public void UISignal_Generic_PassesPayloadAndState()
        {
            var signal = new UISignal<int>();
            var sum = 0;
            var sub = signal.Subscribe(10, (multiplier, value) => sum += multiplier * value);

            signal.Invoke(3);
            Assert.AreEqual(30, sum);

            sub.Dispose();
            signal.Invoke(5);
            Assert.AreEqual(30, sum);
        }

        [Test]
        public void ComponentPool_Prewarm_CreatesDistinctInstances_AndRemoveDoesNotWipeStack()
        {
            var prefabGo = new GameObject("DummyPrefab", typeof(RectTransform), typeof(DummyWidget));
            var prefab = prefabGo.GetComponent<DummyWidget>();
            using var pool = new ComponentPool(dontDestroyOnLoad: false);

            try
            {
                pool.Prewarm(prefab, 3);
                Assert.AreEqual(3, pool.GetPooledCount(prefab));

                var a = pool.Spawn(prefab, null);
                var b = pool.Spawn(prefab, null);
                var c = pool.Spawn(prefab, null);

                Assert.AreNotSame(a, b);
                Assert.AreNotSame(b, c);
                Assert.AreEqual(0, pool.GetPooledCount(prefab));

                pool.Return(a);
                pool.Return(b);
                pool.Return(c);
                Assert.AreEqual(3, pool.GetPooledCount(prefab));

                Assert.IsTrue(pool.Remove(b));
                Assert.AreEqual(2, pool.GetPooledCount(prefab));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(prefabGo);
            }
        }

        [Test]
        public void InteractableGuard_LockAllAndAllowOnly_Works()
        {
            var goA = new GameObject("A", typeof(RectTransform), typeof(DummyWidget));
            var goB = new GameObject("B", typeof(RectTransform), typeof(DummyWidget));
            var a = goA.GetComponent<DummyWidget>();
            var b = goB.GetComponent<DummyWidget>();

            try
            {
                var guard = new InteractableGuard();
                Assert.IsTrue(guard.CanInteract(a));
                Assert.IsTrue(guard.CanInteract(b));

                guard.AllowOnly(a);
                Assert.IsTrue(guard.IsLocked);
                Assert.IsTrue(guard.CanInteract(a));
                Assert.IsFalse(guard.CanInteract(b));

                guard.UnlockAll();
                Assert.IsFalse(guard.IsLocked);
                Assert.IsTrue(guard.CanInteract(b));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(goA);
                UnityEngine.Object.DestroyImmediate(goB);
            }
        }

        [Test]
        public void DefaultLayoutSelector_OrsAspectRanges_AndHandlesZeroHeight()
        {
            var layouts = new[]
            {
                new LayoutScreen.LayoutEntry
                {
                    TargetFilter = new LayoutTargetFilter
                    {
                        CheckAspects = true,
                        Aspects = new[]
                        {
                            new AspectRange { MinAspect = 0.4f, MaxAspect = 0.7f },
                            new AspectRange { MinAspect = 1.6f, MaxAspect = 2.2f }
                        }
                    }
                },
                new LayoutScreen.LayoutEntry()
            };

            var wideMatch = DefaultLayoutSelector.Instance.SelectLayoutIndex(
                layouts,
                new LayoutQueryContext(RuntimePlatform.WebGLPlayer, 1920, 1080));
            Assert.AreEqual(0, wideMatch);

            var squareFallback = DefaultLayoutSelector.Instance.SelectLayoutIndex(
                layouts,
                new LayoutQueryContext(RuntimePlatform.WebGLPlayer, 1000, 1000));
            Assert.AreEqual(1, squareFallback);

            var zeroHeight = DefaultLayoutSelector.Instance.SelectLayoutIndex(
                layouts,
                new LayoutQueryContext(RuntimePlatform.WebGLPlayer, 1000, 0));
            Assert.AreEqual(1, zeroHeight);
        }
    }
}
