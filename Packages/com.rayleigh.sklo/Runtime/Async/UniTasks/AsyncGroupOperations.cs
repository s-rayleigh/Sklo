using System;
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
                await UniTask.WhenAll(tasks);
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
        public static async UniTaskVoid ShowQueued<TScreen, T>(UniTask<T> show, TScreen screen,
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

        private static UniTask WhenOperationsCompleted(BaseScreenGroup group)
        {
            var source = new UniTaskCompletionSource();

            void OnCompleted()
            {
                group.OperationsCompleted -= OnCompleted;
                source.TrySetResult();
            }

            group.OperationsCompleted += OnCompleted;
            return source.Task;
        }
    }
}
