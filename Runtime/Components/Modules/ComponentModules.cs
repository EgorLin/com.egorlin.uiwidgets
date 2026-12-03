using System;
using EgorLin.UIWidgets.Core;
using UnityEngine;

namespace EgorLin.UIWidgets.Components
{
    public interface IButtonModule : IWidgetModule
    {
        void OnClick();
        void OnPointerDown();
        void OnPointerUp();
    }

    public interface ITextModule : IWidgetModule
    {
        void OnTextChanged(string text);
        void OnValueChanged(double value);
    }

    public interface IImageModule : IWidgetModule
    {
        void OnSpriteChanged(Sprite sprite);
    }

    public interface IListModule : IWidgetModule
    {
        void OnItemAdded(UIWidget item);
        void OnItemRemoving(UIWidget item);
        void OnItemRemoved(UIWidget item);
        void OnListCleared();
    }

    [Serializable]
    public abstract class ButtonModule : WidgetModule, IButtonModule
    {
        protected ButtonWidget ButtonOwner => Owner as ButtonWidget;

        public virtual void OnClick() { }
        public virtual void OnPointerDown() { }
        public virtual void OnPointerUp() { }
    }

    [Serializable]
    public abstract class TextModule : WidgetModule, ITextModule
    {
        protected TextWidget TextOwner => Owner as TextWidget;

        public virtual void OnTextChanged(string text) { }
        public virtual void OnValueChanged(double value) { }
    }

    [Serializable]
    public abstract class ImageModule : WidgetModule, IImageModule
    {
        protected ImageWidget ImageOwner => Owner as ImageWidget;

        public virtual void OnSpriteChanged(Sprite sprite) { }
    }

    [Serializable]
    public abstract class ListModule : WidgetModule, IListModule
    {
        public virtual void OnItemAdded(UIWidget item) { }
        public virtual void OnItemRemoving(UIWidget item) { }
        public virtual void OnItemRemoved(UIWidget item) { }
        public virtual void OnListCleared() { }
    }
}
