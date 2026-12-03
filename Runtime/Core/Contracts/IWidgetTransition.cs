using System.Threading;
using Cysharp.Threading.Tasks;

namespace EgorLin.UIWidgets.Core
{
    /// <summary>
    /// Pluggable animation/transition hook for widgets and screens.
    /// </summary>
    public interface IWidgetTransition
    {
        UniTask PlayShowAsync(CancellationToken ct);
        UniTask PlayHideAsync(CancellationToken ct);
        void SetShownImmediate();
        void SetHiddenImmediate();
    }
}
