using UnityEngine;

namespace Rayleigh.Sklo.Async.Awaitables
{
    internal static class AwaitableExtensions
    {
        /// <summary>
        /// Runs an awaitable without awaiting it. An exception it finishes with is logged by Unity.
        /// </summary>
        /// <remarks>
        /// An awaitable that is never awaited loses its exception and is not returned to Unity's pool.
        /// </remarks>
        public static async void Forget(this Awaitable awaitable) => await awaitable;

        /// <summary>
        /// A completed awaitable for the default implementations of the callbacks. Awaitables are pooled and can be
        /// awaited only once, so a new one is returned on each call.
        /// </summary>
#pragma warning disable CS1998 // Async method lacks 'await' operators
        public static async Awaitable Completed()
        {
        }
#pragma warning restore CS1998
    }
}
