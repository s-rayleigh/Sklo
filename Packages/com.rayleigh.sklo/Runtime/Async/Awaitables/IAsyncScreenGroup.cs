using System.Threading;
using UnityEngine;

namespace Rayleigh.Sklo.Async.Awaitables
{
    /// <summary>
    /// Lets an async screen hide itself from its group.
    /// </summary>
    internal interface IAsyncScreenGroup
    {
        Awaitable HideScreen(AsyncScreen screen, CancellationToken cancellationToken);
    }
}
