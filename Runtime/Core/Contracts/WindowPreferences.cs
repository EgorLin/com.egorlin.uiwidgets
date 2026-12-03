using System;
using EgorLin.UIWidgets.Core.Attributes;
using UnityEngine;

namespace EgorLin.UIWidgets.Core
{
    [Serializable]
    public struct WindowPreferences
    {
        [Layer] public int Layer;
        public bool SingleInstance;
        public bool FullCoverage;
        public bool TakeFocus;
        public bool AddToHistory;
        public RenderMode RenderMode;
        public bool OverrideSortingLayer;
        public string SortingLayerName;
        public bool PoolInstance;

        public static WindowPreferences Default => new WindowPreferences
        {
            Layer = 0,
            SingleInstance = true,
            FullCoverage = false,
            TakeFocus = true,
            AddToHistory = false,
            RenderMode = RenderMode.ScreenSpaceOverlay,
            OverrideSortingLayer = false,
            SortingLayerName = null,
            PoolInstance = true
        };
    }
}
