using System;
using System.Threading;
using System.Threading.Tasks;
using Rayleigh.Sklo.ScreenGroups;
using Rayleigh.Sklo.Screens;
using UnityEngine.Pool;

namespace Rayleigh.Sklo.Async.Tasks
{
    /// <summary>
    /// Awaiting code shared by the async groups of this flavour.
    /// </summary>
    internal static class AsyncGroupOperations
    {
        /// <summary>
        /// Notifies screens and layers of the operation, awaits them and ends the operation.
        /// </summary>
        public static async Task Run<TScreen>(AsyncScreenGroup<TScreen, Task> group, ScreenOperation operation,
            CancellationToken cancellationToken) where TScreen : BaseScreen
        {
            CancellationTokenSource linkedSource = null;
            try
            {
                var token = group.GetOperationToken(cancellationToken, out linkedSource);
                using var _ = ListPool<Task>.Get(out var tasks);
                AsyncScreenGroup<TScreen, Task>.CollectTasks(operation, tasks, token);
                await Task.WhenAll(tasks);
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
        public static async Task ShowQueued<TScreen, T>(Task<T> show, TScreen screen,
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

        public static async Task Destroy<TScreen>(AsyncScreenGroup<TScreen, Task> group,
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

        private static Task WhenOperationsCompleted(BaseScreenGroup group)
        {
            var source = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

            void OnCompleted()
            {
                group.OperationsCompleted -= OnCompleted;
                source.TrySetResult(true);
            }

            group.OperationsCompleted += OnCompleted;
            return source.Task;
        }
    }
}
