using System.Threading;
using System.Threading.Tasks;

namespace Rayleigh.Sklo.Async.Tasks
{
    /// <summary>
    /// Lets an async screen hide itself from its group.
    /// </summary>
    internal interface IAsyncScreenGroup
    {
        Task HideScreen(AsyncScreen screen, CancellationToken cancellationToken);
    }
}
