using System;
using System.Collections.Generic;
using System.Threading;
using Rayleigh.Sklo.Async;
using Rayleigh.Sklo.Callbacks;
using Rayleigh.Sklo.LayerViews.Providers;
using Rayleigh.Sklo.ScreenGroups.Cores;
using Rayleigh.Sklo.ScreenGroups.Queues;
using Rayleigh.Sklo.ScreenManagers;
using Rayleigh.Sklo.Screens;
using UnityEngine.Pool;

namespace Rayleigh.Sklo.ScreenGroups
{
    /// <summary>
    /// Base class of asynchronous screen groups.
    /// </summary>
    /// <typeparam name="TScreen">Screen type of the group.</typeparam>
    /// <typeparam name="TTask">Task type of the flavour.</typeparam>
    public abstract class AsyncScreenGroup<TScreen, TTask> : BaseScreenGroup, IScreenQueueTarget<TScreen>
        where TScreen : BaseScreen
    {
        private readonly ScreenList<TScreen> _screens;
        private readonly CancellationTokenSource _destroyCancellation = new();

        /// <summary>
        /// Displayed screens, back to front.
        /// </summary>
        public new IReadOnlyList<TScreen> Screens => _screens;

        internal AsyncScreenGroup(BaseScreenManager manager, ILayerViewProvider layerViewProvider,
            string containerName, Func<BaseScreenGroup, GroupCore> coreFactory)
            : base(manager, layerViewProvider, $"{containerName}<{typeof(TScreen).Name}>", coreFactory)
        {
            _screens = new ScreenList<TScreen>(Core.Screens);
        }

        /// <summary>
        /// Destroys the group: waits for the operation in progress, detaches its queues, hides all its screens
        /// ignoring blocking, unregisters it from the groups it blocks and from the manager, and destroys its
        /// container.
        /// </summary>
        /// <param name="cancellationToken">
        /// Makes the callbacks of the operation in progress and of hiding the screens finish immediately.
        /// The group is destroyed anyway.
        /// </param>
        public abstract TTask DestroyAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets a token for the callbacks of an operation. It is canceled when the caller's token is canceled or
        /// when the group is being destroyed with a canceled token.
        /// </summary>
        /// <param name="cancellationToken">Token of the caller.</param>
        /// <param name="linkedSource">Source to dispose when the operation ends, or null.</param>
        internal CancellationToken GetOperationToken(CancellationToken cancellationToken,
            out CancellationTokenSource linkedSource)
        {
            if (!cancellationToken.CanBeCanceled)
            {
                linkedSource = null;
                return _destroyCancellation.Token;
            }

            linkedSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken,
                _destroyCancellation.Token);
            return linkedSource.Token;
        }

        /// <summary>
        /// Makes callbacks of the operations in progress finish immediately.
        /// </summary>
        internal void CancelOperations() => _destroyCancellation.Cancel();

        /// <summary>
        /// Starts the callbacks of the operation's screens and layers. A callback that throws before returning
        /// its task has its exception stored in the operation and is not added to the lists.
        /// </summary>
        /// <param name="operation">The operation whose callbacks are started. It must have begun.</param>
        /// <param name="started">Receives the started callbacks, in the order of their tasks.</param>
        /// <param name="tasks">Receives the tasks of the started callbacks.</param>
        /// <param name="cancellationToken">The operation token, passed to each callback.</param>
        internal static void StartOperationCallbacks(ScreenOperation operation, List<OperationCallback> started,
            List<TTask> tasks, CancellationToken cancellationToken)
        {
            using var _ = ListPool<OperationCallback>.Get(out var callbacks);
            operation.GetCallbacks(callbacks);

            for (var i = 0; i < callbacks.Count; i++)
            {
                try
                {
                    tasks.Add(StartCallback(callbacks[i], cancellationToken));
                    started.Add(callbacks[i]);
                }
                catch (Exception exception)
                {
                    operation.AddCallbackException(callbacks[i], exception, cancellationToken);
                }
            }
        }

        private static TTask StartCallback(in OperationCallback callback, CancellationToken cancellationToken)
        {
            if (callback.Layer is null)
            {
                var screen = (IAsyncScreen<TTask>)callback.Screen;
                return callback.Kind switch
                {
                    CallbackKind.Show => screen.NotifyShown(cancellationToken),
                    CallbackKind.Hide => screen.NotifyHidden(cancellationToken),
                    _ => throw new ArgumentOutOfRangeException(nameof(callback.Kind))
                };
            }

            var layer = (IAsyncLayer<TTask>)callback.Layer;
            return callback.Kind switch
            {
                CallbackKind.Show => layer.NotifyShown(cancellationToken),
                CallbackKind.Transition => layer.NotifyTransition(cancellationToken),
                CallbackKind.Hide => layer.NotifyHidden(cancellationToken),
                _ => throw new ArgumentOutOfRangeException(nameof(callback.Kind))
            };
        }

        /// <summary>
        /// Starts showing a screen taken from a queue. The group must become busy before this method returns.
        /// </summary>
        internal abstract void ShowQueued(TScreen screen, Action<TScreen, Exception> showFailed);

        bool IScreenQueueTarget<TScreen>.IsReady => IsReady;

        event Action IScreenQueueTarget<TScreen>.Ready
        {
            add => Ready += value;
            remove => Ready -= value;
        }

        void IScreenQueueTarget<TScreen>.ShowQueued(TScreen screen, Action<TScreen, Exception> showFailed) =>
            ShowQueued(screen, showFailed);
    }
}
