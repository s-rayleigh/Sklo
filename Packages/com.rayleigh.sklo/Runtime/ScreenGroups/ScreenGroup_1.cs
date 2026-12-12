using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Threading;
using Rayleigh.Sklo.Callbacks;
using Rayleigh.Sklo.Layers;
using Rayleigh.Sklo.LayerViews.Providers;
using Rayleigh.Sklo.ScreenGroups.Cores;
using Rayleigh.Sklo.ScreenGroups.Queues;
using Rayleigh.Sklo.ScreenManagers;
using Rayleigh.Sklo.Screens;
using UnityEngine.Pool;

namespace Rayleigh.Sklo.ScreenGroups
{
    /// <summary>
    /// Base class of synchronous screen groups.
    /// </summary>
    public abstract class ScreenGroup<TScreen> : BaseScreenGroup, IScreenQueueTarget<TScreen>, ISyncScreenGroup
        where TScreen : Screen
    {
        private readonly ScreenList<TScreen> _screens;

        /// <summary>
        /// Displayed screens, back to front.
        /// </summary>
        public new IReadOnlyList<TScreen> Screens => _screens;

        internal ScreenGroup(BaseScreenManager manager, ILayerViewProvider layerViewProvider,
            string containerName, Func<BaseScreenGroup, GroupCore> coreFactory)
            : base(manager, layerViewProvider, $"{containerName}<{typeof(TScreen).Name}>", coreFactory)
        {
            _screens = new ScreenList<TScreen>(Core.Screens);
        }

        /// <summary>
        /// Destroys the group: detaches its queues, hides all its screens ignoring blocking, unregisters it from
        /// the groups it blocks and from the manager, and destroys its container.
        /// </summary>
        /// <exception cref="InvalidOperationException">An operation is in progress.</exception>
        public void Destroy()
        {
            ThrowIfNotActive();
            if (IsBusy)
                throw new InvalidOperationException("Cannot destroy a group while an operation is in progress.");

            BeginDestroy();
            Exception statusError;
            try
            {
                var operation = BeginDestroyHide();
                if (operation is not null)
                    Run(operation);
            }
            finally
            {
                statusError = FinishDestroy();
            }

            // Not reached when hiding failed: that exception takes priority.
            if (statusError is not null)
                ExceptionDispatchInfo.Capture(statusError).Throw();
        }

        internal override void DestroyOnDispose()
        {
            if (IsActive)
                Destroy();
        }

        /// <summary>
        /// Notifies screens and layers of the operation and ends it. Throws the exception of the first failed
        /// callback once the operation has ended.
        /// </summary>
        internal void Run(ScreenOperation operation)
        {
            try
            {
                Notify(operation);
            }
            finally
            {
                EndOperation(operation);
            }
        }

        /// <summary>
        /// Calls every callback of the operation, even after one of them fails, and stores the exceptions in the
        /// operation.
        /// </summary>
        private static void Notify(ScreenOperation operation)
        {
            using var _ = ListPool<OperationCallback>.Get(out var callbacks);
            operation.GetCallbacks(callbacks);

            for (var i = 0; i < callbacks.Count; i++)
            {
                try
                {
                    Call(callbacks[i]);
                }
                catch (Exception exception)
                {
                    operation.AddCallbackException(callbacks[i], exception, CancellationToken.None);
                }
            }
        }

        private static void Call(in OperationCallback callback)
        {
            if (callback.Layer is null)
            {
                var screen = (Screen)callback.Screen;
                switch (callback.Kind)
                {
                    case CallbackKind.Show:
                        screen.NotifyShown();
                        break;
                    case CallbackKind.Hide:
                        screen.NotifyHidden();
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(callback.Kind));
                }

                return;
            }

            var layer = (ScreenLayer)callback.Layer;
            switch (callback.Kind)
            {
                case CallbackKind.Show:
                    layer.NotifyShown();
                    break;
                case CallbackKind.Transition:
                    layer.NotifyTransition();
                    break;
                case CallbackKind.Hide:
                    layer.NotifyHidden();
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(callback.Kind));
            }
        }

        /// <summary>
        /// Shows a screen taken from a queue. Errors are thrown to the queue.
        /// </summary>
        internal abstract void ShowQueued(TScreen screen);

        /// <summary>
        /// Hides the screen the way <see cref="Screen.Hide"/> describes for this group type.
        /// </summary>
        internal abstract void HideScreen(TScreen screen);

        void ISyncScreenGroup.HideScreen(Screen screen) => HideScreen((TScreen)screen);

        bool IScreenQueueTarget<TScreen>.IsReady => IsReady;

        event Action IScreenQueueTarget<TScreen>.Ready
        {
            add => Ready += value;
            remove => Ready -= value;
        }

        void IScreenQueueTarget<TScreen>.ShowQueued(TScreen screen, Action<TScreen, Exception> showFailed) =>
            ShowQueued(screen);
    }
}
