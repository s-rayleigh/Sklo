// Generated from Runtime/Async/Tasks/AsyncGroupOperations.cs by Tools/sync-flavours.sh.
// Edit that file and rerun the script instead of this one.

using System;
using System.Runtime.ExceptionServices;
using System.Threading;
using Rayleigh.Sklo.Callbacks;
using Rayleigh.Sklo.ScreenGroups;
using Rayleigh.Sklo.Screens;
using UnityEngine;
using UnityEngine.Pool;

namespace Rayleigh.Sklo.Async.Awaitables
{
    /// <summary>
    /// Awaiting code shared by the async groups of this flavour.
    /// </summary>
    internal static class AsyncGroupOperations
    {
        /// <summary>
        /// Notifies screens and layers of the operation, awaits them and ends the operation. Throws the exception
        /// of the first failed callback, or the first <see cref="OperationCanceledException"/> if none failed,
        /// once the operation has ended.
        /// </summary>
        /// <remarks>
        /// Every callback is awaited, even after one of them fails, so the operation never ends while a callback
        /// is still running. The callbacks are already running, so awaiting them one by one takes as long as
        /// awaiting them together. Each task is awaited exactly once, which pooled task types require.
        /// </remarks>
        public static async Awaitable Run<TScreen>(AsyncScreenGroup<TScreen, Awaitable> group, ScreenOperation operation,
            CancellationToken cancellationToken) where TScreen : BaseScreen
        {
            CancellationTokenSource linkedSource = null;
            try
            {
                var token = group.GetOperationToken(cancellationToken, out linkedSource);
                using var _1 = ListPool<OperationCallback>.Get(out var started);
                using var _2 = ListPool<Awaitable>.Get(out var tasks);
                AsyncScreenGroup<TScreen, Awaitable>.StartOperationCallbacks(operation, started, tasks, token);

                for (var i = 0; i < tasks.Count; i++)
                {
                    try
                    {
                        await tasks[i];
                    }
                    catch (Exception exception)
                    {
                        operation.AddCallbackException(started[i], exception, token);
                    }
                }
            }
            finally
            {
                linkedSource?.Dispose();
                group.EndOperation(operation);
            }
        }

        /// <summary>
        /// Awaits a show started by a queue and reports its error to the queue.
        /// </summary>
        public static async Awaitable ShowQueued<TScreen, T>(Awaitable<T> show, TScreen screen,
            Action<TScreen, Exception> showFailed)
        {
            try
            {
                await show;
            }
            catch (Exception exception)
            {
                showFailed(screen, exception);
            }
        }

        public static async Awaitable Destroy<TScreen>(AsyncScreenGroup<TScreen, Awaitable> group,
            CancellationToken cancellationToken) where TScreen : BaseScreen
        {
            group.BeginDestroy();
            Exception statusError;
            try
            {
                // Apply the token to the operation in progress too.
                using (cancellationToken.Register(group.CancelOperations))
                {
                    while (group.IsBusy)
                        await Flavour.WhenOperationsCompleted(group);

                    var operation = group.BeginDestroyHide();
                    if (operation is not null)
                        await Run(group, operation, cancellationToken);
                }
            }
            finally
            {
                statusError = group.FinishDestroy();
            }

            // Not reached when hiding failed: that exception takes priority.
            if (statusError is not null)
                ExceptionDispatchInfo.Capture(statusError).Throw();
        }
    }
}
