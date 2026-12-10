using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Threading;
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
        /// Notifies screens and layers of the operation, awaits them and ends the operation.
        /// </summary>
        public static async Awaitable Run<TScreen>(AsyncScreenGroup<TScreen, Awaitable> group,
            ScreenOperation operation, CancellationToken cancellationToken) where TScreen : BaseScreen
        {
            CancellationTokenSource linkedSource = null;
            try
            {
                var token = group.GetOperationToken(cancellationToken, out linkedSource);
                using var _ = ListPool<Awaitable>.Get(out var tasks);
                AsyncScreenGroup<TScreen, Awaitable>.StartCallbacks(operation, tasks, token);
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
            try
            {
                // Apply the token to the operation in progress too.
                using (cancellationToken.Register(group.CancelOperations))
                {
                    while (group.IsBusy)
                        await WhenOperationsCompleted(group);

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
        /// still running. Then rethrows the first exception.
        /// </summary>
        /// <remarks>
        /// Unity has no <c>Awaitable.WhenAll</c>. The callbacks are already running, so awaiting them one by one
        /// takes as long as awaiting them together. Each awaitable is awaited exactly once, as Awaitable requires.
        /// </remarks>
        private static async Awaitable WhenAll(List<Awaitable> tasks)
        {
            Exception error = null;
            for (var i = 0; i < tasks.Count; i++)
            {
                try
                {
                    await tasks[i];
                }
                catch (Exception exception)
                {
                    error ??= exception;
                }
            }

            if (error is not null)
                ExceptionDispatchInfo.Capture(error).Throw();
        }

        private static Awaitable WhenOperationsCompleted(BaseScreenGroup group)
        {
            var source = new AwaitableCompletionSource();

            void OnCompleted()
            {
                group.OperationsCompleted -= OnCompleted;
                source.TrySetResult();
            }

            group.OperationsCompleted += OnCompleted;
            return source.Awaitable;
        }
    }
}
