// Generated from Runtime/Async/Tasks/AsyncGroupOperations.cs by Tools/sync-flavours.sh.
// Edit that file and rerun the script instead of this one.

using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Threading;
using Cysharp.Threading.Tasks;
using Rayleigh.Sklo.ScreenGroups;
using Rayleigh.Sklo.Screens;
using UnityEngine.Pool;

namespace Rayleigh.Sklo.Async.UniTasks
{
    /// <summary>
    /// Awaiting code shared by the async groups of this flavour.
    /// </summary>
    internal static class AsyncGroupOperations
    {
        /// <summary>
        /// Notifies screens and layers of the operation, awaits them and ends the operation.
        /// </summary>
        public static async UniTask Run<TScreen>(AsyncScreenGroup<TScreen, UniTask> group, ScreenOperation operation,
            CancellationToken cancellationToken) where TScreen : BaseScreen
        {
            CancellationTokenSource linkedSource = null;
            try
            {
                var token = group.GetOperationToken(cancellationToken, out linkedSource);
                using var _ = ListPool<UniTask>.Get(out var tasks);
                AsyncScreenGroup<TScreen, UniTask>.StartCallbacks(operation, tasks, token);
                await WhenAll(tasks);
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
        public static async UniTask ShowQueued<TScreen, T>(UniTask<T> show, TScreen screen,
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

        public static async UniTask Destroy<TScreen>(AsyncScreenGroup<TScreen, UniTask> group,
            CancellationToken cancellationToken) where TScreen : BaseScreen
        {
            group.BeginDestroy();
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
                group.FinishDestroy();
            }
        }

        /// <summary>
        /// Awaits every callback, even after one of them fails, so the operation never ends while a callback is
        /// still running. Then rethrows the first exception of a failed callback or, if none failed, the first
        /// <see cref="OperationCanceledException"/>.
        /// </summary>
        /// <remarks>
        /// The callbacks are already running, so awaiting them one by one takes as long as awaiting them together.
        /// Each task is awaited exactly once, which pooled task types require.
        /// </remarks>
        private static async UniTask WhenAll(List<UniTask> tasks)
        {
            Exception fault = null;
            OperationCanceledException cancellation = null;
            
            for (var i = 0; i < tasks.Count; i++)
            {
                try
                {
                    await tasks[i];
                }
                catch (OperationCanceledException exception)
                {
                    cancellation ??= exception;
                }
                catch (Exception exception)
                {
                    // TODO: pass the faults after the first one to the error reporting API once it exists.
                    // Don't log them: the library leaves logging to its users.
                    fault ??= exception;
                }
            }

            var error = fault ?? cancellation;
            if (error is not null)
                ExceptionDispatchInfo.Capture(error).Throw();
        }
    }
}
