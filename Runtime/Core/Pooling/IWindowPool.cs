using System;
using UnityEngine;

namespace EgorLin.UIWidgets.Core
{
    public interface IWindowPool : IDisposable
    {
        T Spawn<T>(T prefab, Transform parent) where T : UIWidget;
        void Return(UIWidget instance);
        void Prewarm<T>(T prefab, int count) where T : UIWidget;
        bool Remove(UIWidget instance);
        void Clear(UIWidget prefab);
        void ClearAll();
        int GetPooledCount(UIWidget prefab);
        int TotalPooledCount { get; }
    }
}
