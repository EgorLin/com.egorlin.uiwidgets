#if UIWIDGETS_EVENTBUS
using EgorLin.EventBus.Keys;
using EgorLin.UIWidgets.Core;

namespace EgorLin.UIWidgets.EventBus
{
    public readonly struct ScreenFocusEvent
    {
        public readonly UIScreen Screen;
        public readonly FocusState FocusState;

        public ScreenFocusEvent(UIScreen screen, FocusState focusState)
        {
            Screen = screen;
            FocusState = focusState;
        }
    }

    public static class UIWidgetsEvents
    {
        public static readonly KeyEvent<UIScreen> OnScreenCreated = KeyEvent<UIScreen>.Create("UIWidgets.OnScreenCreated");
        public static readonly KeyEvent<UIScreen> OnScreenShowBegin = KeyEvent<UIScreen>.Create("UIWidgets.OnScreenShowBegin");
        public static readonly KeyEvent<UIScreen> OnScreenShown = KeyEvent<UIScreen>.Create("UIWidgets.OnScreenShown");
        public static readonly KeyEvent<UIScreen> OnScreenHideBegin = KeyEvent<UIScreen>.Create("UIWidgets.OnScreenHideBegin");
        public static readonly KeyEvent<UIScreen> OnScreenHidden = KeyEvent<UIScreen>.Create("UIWidgets.OnScreenHidden");
        public static readonly KeyEvent<ScreenFocusEvent> OnScreenFocusChanged = KeyEvent<ScreenFocusEvent>.Create("UIWidgets.OnScreenFocusChanged");
        public static readonly KeyEvent<UIScreen> OnScreenDestroyed = KeyEvent<UIScreen>.Create("UIWidgets.OnScreenDestroyed");
    }
}
#endif
