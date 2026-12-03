using System;
using UnityEngine;

namespace EgorLin.UIWidgets.Core
{
    [CreateAssetMenu(menuName = "UIWidgets/Window System Config", fileName = "WindowSystemConfig")]
    public class WindowSystemConfig : ScriptableObject
    {
        [SerializeField] private int _baseSortingOrder = 0;
        [SerializeField] private int _layerOrderStep = 100;
        [SerializeField] private int _screenOrderStep = 10;
        [SerializeField] private string _defaultSortingLayerName = "Default";
        [SerializeField] private bool _dontDestroyOnLoad = true;
        [SerializeField] private string[] _layerNames =
        {
            "Background",
            "HUD",
            "Popup",
            "Overlay",
            "Tutorial",
            "System"
        };

        public int BaseSortingOrder => _baseSortingOrder;
        public int LayerOrderStep => _layerOrderStep;
        public int ScreenOrderStep => _screenOrderStep;
        public string DefaultSortingLayerName => _defaultSortingLayerName;
        public bool PersistAcrossScenes => _dontDestroyOnLoad;
        public string[] LayerNames => _layerNames ?? Array.Empty<string>();

        public int GetSortingOrder(int layer, int indexInLayer)
        {
            return _baseSortingOrder + layer * _layerOrderStep + indexInLayer * _screenOrderStep;
        }

        public static WindowSystemConfig CreateDefaultRuntime()
        {
            return CreateInstance<WindowSystemConfig>();
        }
    }
}
