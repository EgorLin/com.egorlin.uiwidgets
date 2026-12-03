namespace EgorLin.UIWidgets.Core
{
    public interface IWindowLifecycleObserver
    {
        void OnScreenCreated(UIScreen screen) { }
        void OnScreenShowBegin(UIScreen screen) { }
        void OnScreenShown(UIScreen screen) { }
        void OnScreenHideBegin(UIScreen screen) { }
        void OnScreenHidden(UIScreen screen) { }
        void OnScreenFocusChanged(UIScreen screen, FocusState focusState) { }
        void OnScreenDestroyed(UIScreen screen) { }
    }
}
