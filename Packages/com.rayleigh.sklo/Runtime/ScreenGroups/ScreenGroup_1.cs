using System;
using System.Collections.Generic;
using Rayleigh.Sklo.Layers;
using Rayleigh.Sklo.LayerViews.Providers;
using Rayleigh.Sklo.ScreenGroups.Cores;
using Rayleigh.Sklo.ScreenGroups.Queues;
using Rayleigh.Sklo.ScreenManagers;
using Rayleigh.Sklo.Screens;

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
            try
            {
                var operation = BeginDestroyHide();
                if (operation is not null)
                    Run(operation);
            }
            finally
            {
                FinishDestroy();
            }
        }

        internal override void DestroyOnDispose()
        {
            if (IsActive)
                Destroy();
        }

        /// <summary>
        /// Notifies screens and layers of the operation and ends it.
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

        private static void Notify(ScreenOperation operation)
        {
            for (var i = 0; i < operation.HiddenScreens.Count; i++)
                ((Screen)operation.HiddenScreens[i]).NotifyHidden();
            ((Screen)operation.ShownScreen)?.NotifyShown();

            // Returned layers that were not reused are the ones being hidden.
            for (var i = 0; i < operation.ReturnedLayers.Count; i++)
                ((ScreenLayer)operation.ReturnedLayers[i]).NotifyHidden();

            var shownLayers = operation.ShownLayers;
            for (var i = 0; i < shownLayers.Count; i++)
            {
                if (operation.TransitionalLayers.Contains(shownLayers[i]))
                    ((ScreenLayer)shownLayers[i]).NotifyTransition();
            }

            for (var i = 0; i < shownLayers.Count; i++)
            {
                if (!operation.TransitionalLayers.Contains(shownLayers[i]))
                    ((ScreenLayer)shownLayers[i]).NotifyShown();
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
