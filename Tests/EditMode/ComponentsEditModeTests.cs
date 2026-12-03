using EgorLin.UIWidgets.Components;
using EgorLin.UIWidgets.Core;
using NUnit.Framework;
using UnityEngine;

namespace EgorLin.UIWidgets.Tests.EditMode
{
    public class ComponentsEditModeTests
    {
        [Test]
        public void SafeAreaFitter_AppliesNormalizedAnchors_AndInwardPadding()
        {
            var go = new GameObject("SafeArea", typeof(RectTransform), typeof(SafeAreaFitter));
            try
            {
                var fitter = go.GetComponent<SafeAreaFitter>();
                fitter.ConfigureForTests(SafeAreaEdges.All, new Vector4(10f, 20f, 30f, 40f));
                fitter.Apply(new Rect(50f, 40f, 900f, 1880f), 1000, 2000);

                var rect = fitter.RectTransform;
                Assert.AreEqual(0.06f, rect.anchorMin.x, 0.0001f);
                Assert.AreEqual(0.03f, rect.anchorMin.y, 0.0001f);
                Assert.AreEqual(0.92f, rect.anchorMax.x, 0.0001f);
                Assert.AreEqual(0.94f, rect.anchorMax.y, 0.0001f);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void SafeAreaFitter_ZeroScreenDimensions_DoesNotProduceNaN()
        {
            var go = new GameObject("SafeAreaZero", typeof(RectTransform), typeof(SafeAreaFitter));
            try
            {
                var fitter = go.GetComponent<SafeAreaFitter>();
                fitter.RectTransform.anchorMin = new Vector2(0.1f, 0.2f);
                fitter.RectTransform.anchorMax = new Vector2(0.9f, 0.8f);

                fitter.Apply(new Rect(0f, 0f, 0f, 0f), 0, 0);

                Assert.IsFalse(float.IsNaN(fitter.RectTransform.anchorMin.x));
                Assert.IsFalse(float.IsNaN(fitter.RectTransform.anchorMax.y));
                Assert.AreEqual(0.1f, fitter.RectTransform.anchorMin.x, 0.0001f);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void VirtualizedList_BinarySearchVisibleRange_VerticalAndHorizontal()
        {
            var offsets = new[] { 0f, 100f, 200f, 300f, 400f, 500f };
            var sizes = new[] { 100f, 100f, 100f, 100f, 100f, 100f };

            var (first, last) = VirtualizedListWidget<UIWidget>.ComputeVisibleRange(
                offsets, sizes, 6, scrollOffset: 150f, viewportSize: 200f, bufferCount: 1);

            Assert.AreEqual(0, first);
            Assert.AreEqual(4, last);

            var (noBufFirst, noBufLast) = VirtualizedListWidget<UIWidget>.ComputeVisibleRange(
                offsets, sizes, 6, scrollOffset: 250f, viewportSize: 150f, bufferCount: 0);

            Assert.AreEqual(2, noBufFirst);
            Assert.AreEqual(4, noBufLast);
        }
    }
}
