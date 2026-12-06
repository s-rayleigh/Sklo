using System.Threading;
using Cysharp.Threading.Tasks;

namespace Rayleigh.Sklo.Async.UniTasks
{
    /// <summary>
    /// Lets an async screen hide itself from its group.
    /// </summary>
    internal interface IAsyncScreenGroup
    {
        UniTask HideScreen(AsyncScreen screen, CancellationToken cancellationToken);
    }
}
