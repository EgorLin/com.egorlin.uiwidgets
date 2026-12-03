using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace EgorLin.UIWidgets.Core
{
    public interface IWidgetModule
    {
        void Bind(UIWidget owner, IWidgetServiceProvider services);
        UniTask OnInitAsync(CancellationToken ct);
        void OnShowBegin();
        void OnShowEnd();
        void OnHideBegin();
        void OnHideEnd();
        void OnPoolGet();
        void OnPoolReturn();
        void OnInteractableChanged(bool interactable);
        void OnDeInit();
    }

    public interface IScreenModule : IWidgetModule
    {
        void OnFocusGained();
        void OnFocusLost();
        void OnCanvasChanged(Vector2 size, float scaleFactor);
    }

    [Serializable]
    public abstract class WidgetModule : IWidgetModule
    {
        protected UIWidget Owner { get; private set; }
        protected IWidgetServiceProvider Services { get; private set; }

        public void Bind(UIWidget owner, IWidgetServiceProvider services)
        {
            Owner = owner;
            Services = services ?? NullWidgetServiceProvider.Instance;
            OnBind();
        }

        protected virtual void OnBind() { }
        public virtual UniTask OnInitAsync(CancellationToken ct) => UniTask.CompletedTask;
        public virtual void OnShowBegin() { }
        public virtual void OnShowEnd() { }
        public virtual void OnHideBegin() { }
        public virtual void OnHideEnd() { }
        public virtual void OnPoolGet() { }
        public virtual void OnPoolReturn() { }
        public virtual void OnInteractableChanged(bool interactable) { }
        public virtual void OnDeInit() { }
    }

    [Serializable]
    public abstract class ScreenModule : WidgetModule, IScreenModule
    {
        protected UIScreen Screen => Owner as UIScreen;
        protected Canvas Canvas => Screen != null ? Screen.Canvas : null;

        public virtual void OnFocusGained() { }
        public virtual void OnFocusLost() { }
        public virtual void OnCanvasChanged(Vector2 size, float scaleFactor) { }
    }
}
