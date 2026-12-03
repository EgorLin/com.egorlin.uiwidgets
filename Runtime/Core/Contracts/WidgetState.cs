namespace EgorLin.UIWidgets.Core
{
    public enum WidgetState : byte
    {
        Uninitialized = 0,
        Initializing = 1,
        Initialized = 2,
        Showing = 3,
        Shown = 4,
        Hiding = 5,
        Hidden = 6,
        Disposed = 7
    }
}
