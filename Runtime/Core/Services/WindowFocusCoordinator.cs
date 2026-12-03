using System.Collections.Generic;

namespace EgorLin.UIWidgets.Core
{
    internal sealed class WindowFocusCoordinator
    {
        private UIScreen _currentFocused;

        public UIScreen CurrentFocused => _currentFocused;

        public void UpdateFocus(List<ScreenRecord> sortedRecords, List<IWindowLifecycleObserver> observers)
        {
            UIScreen nextFocused = null;

            for (var i = sortedRecords.Count - 1; i >= 0; i--)
            {
                var screen = sortedRecords[i].Screen;
                if (screen != null && screen.IsVisible && screen.Preferences.TakeFocus)
                {
                    nextFocused = screen;
                    break;
                }
            }

            if (ReferenceEquals(_currentFocused, nextFocused))
            {
                return;
            }

            var previous = _currentFocused;
            _currentFocused = nextFocused;

            if (previous != null)
            {
                previous.SetFocusState(FocusState.Unfocused);
                NotifyFocusChanged(observers, previous, FocusState.Unfocused);
            }

            if (nextFocused != null)
            {
                nextFocused.SetFocusState(FocusState.Focused);
                NotifyFocusChanged(observers, nextFocused, FocusState.Focused);
            }
        }

        public void Clear()
        {
            _currentFocused = null;
        }

        private static void NotifyFocusChanged(
            List<IWindowLifecycleObserver> observers,
            UIScreen screen,
            FocusState state)
        {
            for (var i = 0; i < observers.Count; i++)
            {
                observers[i]?.OnScreenFocusChanged(screen, state);
            }
        }
    }
}
