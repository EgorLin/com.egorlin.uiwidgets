using EgorLin.UIWidgets.Core;
using UnityEngine;

namespace EgorLin.UIWidgets.Components
{
    public sealed class SafeAreaFitter : UIWidget
    {
        [SerializeField] private SafeAreaConfig _config;
        [SerializeField] private SafeAreaEdges _edges = SafeAreaEdges.All;
        [SerializeField] private Vector4 _paddingPixels;

        private Rect _lastSafeArea;
        private int _lastWidth;
        private int _lastHeight;

        internal void ConfigureForTests(SafeAreaEdges edges, Vector4 paddingPixels, SafeAreaConfig config = null)
        {
            _edges = edges;
            _paddingPixels = paddingPixels;
            _config = config;
        }

        private void OnEnable()
        {
            ApplyCurrentIfChanged();
        }

        private void OnRectTransformDimensionsChange()
        {
            ApplyCurrentIfChanged();
        }

        public void ApplyCurrentIfChanged()
        {
            var safeArea = Screen.safeArea;
            var w = Screen.width;
            var h = Screen.height;

            if (safeArea == _lastSafeArea && w == _lastWidth && h == _lastHeight)
            {
                return;
            }

            _lastSafeArea = safeArea;
            _lastWidth = w;
            _lastHeight = h;

            Apply(safeArea, w, h);
        }

        public void Apply(Rect safeArea, int screenWidth, int screenHeight)
        {
            if (screenWidth <= 0 || screenHeight <= 0)
            {
                return;
            }

            var edges = _config != null ? _config.Edges : _edges;
            var padding = _config != null ? _config.PaddingPixels : _paddingPixels;

            var xMin = (edges & SafeAreaEdges.Left) != 0 ? safeArea.xMin + padding.x : 0f;
            var yMin = (edges & SafeAreaEdges.Bottom) != 0 ? safeArea.yMin + padding.y : 0f;
            var xMax = (edges & SafeAreaEdges.Right) != 0 ? safeArea.xMax - padding.z : screenWidth;
            var yMax = (edges & SafeAreaEdges.Top) != 0 ? safeArea.yMax - padding.w : screenHeight;

            var anchorMin = new Vector2(
                Mathf.Clamp01(xMin / screenWidth),
                Mathf.Clamp01(yMin / screenHeight));
            var anchorMax = new Vector2(
                Mathf.Clamp01(xMax / screenWidth),
                Mathf.Clamp01(yMax / screenHeight));

            if (anchorMax.x < anchorMin.x)
            {
                anchorMax.x = anchorMin.x;
            }

            if (anchorMax.y < anchorMin.y)
            {
                anchorMax.y = anchorMin.y;
            }

            var rect = RectTransform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
