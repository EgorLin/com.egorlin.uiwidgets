using System.Threading;
using Cysharp.Threading.Tasks;

namespace EgorLin.UIWidgets.Core
{
    public interface IResultWindow<TResult>
    {
        UniTask<TResult> WaitForResultAsync(CancellationToken ct = default);
    }
}
