using Rayleigh.Sklo.ScreenGroups;
using UnityEngine;

namespace Rayleigh.Sklo.Async.Awaitables
{
    /// <summary>
    /// The part of the flavour that depends on its task type beyond its name. Every flavour has its own
    /// <c>Flavour</c> class with the same members, so the rest of the flavour's code is the same in all of them.
    /// </summary>
    /// <remarks>
    /// <para>Public members must not have "Task" in their names.</para>
    /// <para>
    /// Unity has no <c>Awaitable.CompletedTask</c>, and an <see cref="Awaitable"/> is pooled and can be awaited only
    /// once, so the members return a new awaitable on each call.
    /// </para>
    /// </remarks>
    internal static class Flavour
    {
        /// <summary>
        /// A completed awaitable, for the default implementations of the callbacks.
        /// </summary>
#pragma warning disable CS1998 // Async method lacks 'await' operators
        public static async Awaitable Completed()
        {
        }
#pragma warning restore CS1998

        /// <summary>
        /// Finishes when the last operation of the group in progress ends.
        /// </summary>
        public static Awaitable WhenOperationsCompleted(BaseScreenGroup group)
        {
            var source = new AwaitableCompletionSource();

            group.OperationsCompleted += OnCompleted;
            return source.Awaitable;

            void OnCompleted()
            {
                group.OperationsCompleted -= OnCompleted;
                source.TrySetResult();
            }
        }

        /// <summary>
        /// Runs an awaitable without awaiting it.
        /// </summary>
        /// <remarks>
        /// An awaitable that is never awaited is not returned to Unity's pool, so this method awaits it. An exception
        /// it finishes with is unhandled and Unity logs it.
        /// </remarks>
        // TODO: pass the exception to the error reporting API once it exists, instead of leaving it unhandled.
        public static async void Forget(this Awaitable awaitable) => await awaitable;
    }
}
