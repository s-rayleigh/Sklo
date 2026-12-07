using System;
using System.Collections.Generic;
using Rayleigh.Sklo.Layers;
using Rayleigh.Sklo.LayerViews.Providers;
using Rayleigh.Sklo.ScreenGroups.Cores;
using Rayleigh.Sklo.ScreenGroups.Queues;
using Rayleigh.Sklo.ScreenManagers;
using Rayleigh.Sklo.Screens;
using UnityEngine;
using UnityEngine.Pool;
using Object = UnityEngine.Object;

namespace Rayleigh.Sklo.ScreenGroups
{
    /// <summary>
    /// Base class of all screen groups. Holds the parts shared by all group types and flavours:
    /// the container, layer manager, events, operation state, blocking and queues.
    /// </summary>
    /// <remarks>
    /// Groups are created only by a screen manager, with its <c>Add*</c> methods.
    /// </remarks>
    public abstract class BaseScreenGroup : IScreenGroup
    {
        private enum State
        {
            Active,
            Destroying,
            Destroyed
        }

        private readonly BaseScreenManager _manager;

        /// <summary>
        /// Groups that block this group.
        /// </summary>
        private readonly List<BaseScreenGroup> _blockers = new();

        /// <summary>
        /// Groups blocked by this group.
        /// </summary>
        private readonly List<BaseScreenGroup> _blocked = new();

        /// <summary>
        /// Queues that target this group.
        /// </summary>
        private readonly List<IScreenQueue> _queues = new();

        private int _operationCount;
        private State _state;

        internal readonly RectTransform Container;
        internal readonly LayerManager LayerManager;
        internal readonly GroupCore Core;

        public BaseScreenManager Manager => _manager;

        public IReadOnlyList<BaseScreen> Screens => Core.Screens;

        public bool IsEmpty => Core.Screens.Count == 0;

        public bool IsBusy => _operationCount > 0;

        public bool IsIdle => IsEmpty && !IsBusy;

        public bool IsBlocked
        {
            get
            {
                for (var i = 0; i < _blockers.Count; i++)
                {
                    if (!_blockers[i].IsIdle)
                        return true;
                }

                return false;
            }
        }

        /// <summary>
        /// The group is not destroyed and is not being destroyed.
        /// </summary>
        internal bool IsActive => _state is State.Active;

        /// <summary>
        /// The group is idle and not blocked, so a queue can show the next screen in it.
        /// </summary>
        internal bool IsReady => IsActive && IsIdle && !IsBlocked;

        /// <summary>
        /// Raised when the group becomes ready, see <see cref="IsReady"/>.
        /// </summary>
        internal event Action Ready;

        /// <summary>
        /// Raised when the last operation in progress has ended.
        /// </summary>
        internal event Action OperationsCompleted;

        #region Events

        public event Action<BaseScreenLayer> BeforeLayerShow;
        public event Action<BaseScreenLayer> AfterLayerShow;
        public event Action<BaseScreenLayer> BeforeLayerHide;
        public event Action<BaseScreenLayer> AfterLayerHide;
        public event Action<BaseScreen> BeforeScreenShow;
        public event Action<BaseScreen> AfterScreenShow;
        public event Action<BaseScreen> BeforeScreenHide;
        public event Action<BaseScreen> AfterScreenHide;

        #endregion Events

        internal BaseScreenGroup(BaseScreenManager manager, ILayerViewProvider layerViewProvider,
            string containerName, Func<BaseScreenGroup, GroupCore> coreFactory)
        {
            _manager = manager ?? throw new ArgumentNullException(nameof(manager));
            LayerManager = new LayerManager(layerViewProvider ?? manager.LayerViewProvider);
            Core = coreFactory(this);
            Container = CreateContainer(containerName, manager.ViewsParent);
        }

        internal static RectTransform CreateContainer(string name, Transform parent)
        {
            var rectTransform = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rectTransform.SetParent(parent, false);
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
            return rectTransform;
        }

        #region Operations

        internal void ThrowIfProcessBegun()
        {
            if (IsBusy)
            {
                throw new InvalidOperationException(
                    "Cannot start an operation because another operation of this group is in progress.");
            }
        }

        internal void ThrowIfBlocked()
        {
            if (IsBlocked)
            {
                throw new InvalidOperationException(
                    "Cannot show or hide a screen in this group while a group that blocks it is not idle.");
            }
        }

        internal void ThrowIfNotActive()
        {
            if (!IsActive)
                throw new InvalidOperationException("The group is destroyed.");
        }

        /// <summary>
        /// Throws if an operation cannot begin.
        /// </summary>
        /// <param name="exclusive">Whether the operation requires that no other operation is in progress.</param>
        /// <param name="forDestroy">
        /// The operation hides screens of a group that is being destroyed. It ignores blocking.
        /// </param>
        internal void ThrowIfCannotBeginOperation(bool exclusive, bool forDestroy = false)
        {
            if (forDestroy)
            {
                if (_state is not State.Destroying)
                    throw new InvalidOperationException("The group is not being destroyed.");
                return;
            }

            ThrowIfNotActive();
            if (exclusive)
                ThrowIfProcessBegun();
            ThrowIfBlocked();
        }

        /// <summary>
        /// Marks an operation as in progress. Must be followed by <see cref="EndOperation"/> or
        /// <see cref="AbortOperation"/>.
        /// </summary>
        /// <param name="exclusive">Whether the operation requires that no other operation is in progress.</param>
        /// <param name="forDestroy">
        /// The operation hides screens of a group that is being destroyed. It ignores blocking.
        /// </param>
        /// <param name="validate">
        /// Whether to call <see cref="ThrowIfCannotBeginOperation"/>. Pass false when it was already called with
        /// the same arguments, for example to validate before changing the state of the group.
        /// </param>
        internal ScreenOperation BeginOperation(bool exclusive, bool forDestroy = false, bool validate = true)
        {
            if (validate)
                ThrowIfCannotBeginOperation(exclusive, forDestroy);
            _operationCount++;
            return ScreenOperation.Get();
        }

        internal void BeginShowScreenInternal(ScreenOperation operation, BaseScreen screen, RectTransform parent)
        {
            operation.ShownScreen = screen;
            screen.GroupInternal = this;

            using var _ = ListPool<PendingLayerArgs>.Get(out var pendingLayerArgs);
            screen.Compose(LayerManager, operation, pendingLayerArgs, parent);

            var layers = operation.ShownLayers;
            for (var i = 0; i < layers.Count; i++)
            {
                var layer = layers[i];
                layer.Screen = screen;
                screen.OrderedLayers.Add(layer);
            }

            ApplyLayerOrder(operation);

            for (var i = 0; i < layers.Count; i++)
                RaiseBeforeLayerShow(layers[i]);

            // Layers are fully initialized at this point, so they can receive their arguments.
            for (var i = 0; i < pendingLayerArgs.Count; i++)
                pendingLayerArgs[i].Apply();

            RaiseBeforeScreenShow(screen);
        }

        /// <summary>
        /// Sets the sibling order of the views of the shown screen and of the screen it replaces.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Transitional layers are placed first, in the order of the new screen. Then the rest of the old screen's
        /// layers, and after them the rest of the new screen's layers, are inserted from the bottom up. Each one is
        /// placed right above the layer that precedes it in its own screen, and a layer that has no preceding layer
        /// goes to the bottom.
        /// </para>
        /// <para>
        /// Once the old layers are released, the new screen's layers are in the order of its compositor. While the
        /// transition runs, the outgoing layers stay above the incoming layers that take their place, so they can
        /// animate out on top of them. Screens may have any number of layers.
        /// </para>
        /// <para>
        /// Reused transitional layers and pooled views keep their old sibling index, so the order is applied
        /// to every view.
        /// </para>
        /// </remarks>
        private static void ApplyLayerOrder(ScreenOperation operation)
        {
            var transitional = operation.TransitionalLayers;
            var newLayers = operation.ShownLayers;

            using var _ = ListPool<BaseScreenLayer>.Get(out var order);

            for (var i = 0; i < newLayers.Count; i++)
            {
                if (transitional.Contains(newLayers[i]))
                    order.Add(newLayers[i]);
            }

            InsertRemaining(operation.HiddenLayers);
            InsertRemaining(newLayers);

            for (var i = 0; i < order.Count; i++)
                order[i].View.transform.SetAsLastSibling();
            return;

            void InsertRemaining(List<BaseScreenLayer> layers)
            {
                for (var i = 0; i < layers.Count; i++)
                {
                    var layer = layers[i];
                    if (transitional.Contains(layer))
                        continue;

                    // Layers are inserted from the bottom up, so the preceding one is already in the order.
                    var index = i == 0 ? 0 : order.IndexOf(layers[i - 1]) + 1;
                    order.Insert(index, layer);
                }
            }
        }

        internal void BeginHideScreenInternal(ScreenOperation operation, BaseScreen screen)
        {
            operation.HiddenScreens.Add(screen);

            var start = operation.HiddenLayers.Count;
            foreach (var layer in screen.OrderedLayers)
            {
                operation.HiddenLayers.Add(layer);
                // Return layers to the operation, so transitional ones can be reused by the next screen.
                operation.ReturnedLayers.Add(layer);
            }

            screen.OrderedLayers.Clear();

            for (var i = start; i < operation.HiddenLayers.Count; i++)
                RaiseBeforeLayerHide(operation.HiddenLayers[i]);

            RaiseBeforeScreenHide(screen);
        }

        /// <summary>
        /// Raises the "after" events, releases layers that were not reused and ends the operation.
        /// </summary>
        internal void EndOperation(ScreenOperation operation)
        {
            try
            {
                var shownScreen = operation.ShownScreen;
                if (shownScreen is not null)
                {
                    for (var i = 0; i < operation.ShownLayers.Count; i++)
                        RaiseAfterLayerShow(operation.ShownLayers[i]);
                    RaiseAfterScreenShow(shownScreen);
                }

                for (var i = 0; i < operation.HiddenLayers.Count; i++)
                    RaiseAfterLayerHide(operation.HiddenLayers[i]);
                for (var i = 0; i < operation.HiddenScreens.Count; i++)
                    RaiseAfterScreenHide(operation.HiddenScreens[i]);
            }
            finally
            {
                CompleteOperation(operation);
            }
        }

        /// <summary>
        /// Ends an operation whose Begin failed. Releases the layers of the screen that failed to show
        /// together with the returned layers, without raising "after" events.
        /// </summary>
        internal void AbortOperation(ScreenOperation operation)
        {
            var shownScreen = operation.ShownScreen;
            if (shownScreen is not null)
            {
                shownScreen.OrderedLayers.Clear();
                LayerManager.ReleaseAll(operation.ShownLayers);
                if (shownScreen.GroupInternal == this)
                    shownScreen.GroupInternal = null;
                shownScreen.ParentContainer = null;
            }

            CompleteOperation(operation);
        }

        private void CompleteOperation(ScreenOperation operation)
        {
            try
            {
                LayerManager.ReleaseAll(operation.ReturnedLayers);

                for (var i = 0; i < operation.HiddenScreens.Count; i++)
                {
                    var screen = operation.HiddenScreens[i];
                    if (screen.GroupInternal == this)
                        screen.GroupInternal = null;
                    screen.ParentContainer = null;
                }

                // Destroy containers after the layers are released, so pooled views are not destroyed with them.
                for (var i = 0; i < operation.ContainersToDestroy.Count; i++)
                {
                    var container = operation.ContainersToDestroy[i];
                    if (container)
                        Object.Destroy(container.gameObject);
                }
            }
            finally
            {
                ScreenOperation.Release(operation);
                _operationCount--;
                OnOperationEnded();
            }
        }

        private void OnOperationEnded()
        {
            if (IsActive && IsIdle)
            {
                // The group's own queues are resolved first. If one of them shows the next screen,
                // the blocked groups see that this group is busy and stay blocked.
                if (!IsBlocked)
                    Ready?.Invoke();
                NotifyBlockedGroups();
            }

            if (_operationCount == 0)
                OperationsCompleted?.Invoke();
        }

        private void NotifyBlockedGroups()
        {
            if (_blocked.Count == 0)
                return;

            using var _ = ListPool<BaseScreenGroup>.Get(out var blocked);
            blocked.AddRange(_blocked);
            for (var i = 0; i < blocked.Count; i++)
                blocked[i].OnBlockerIdle();
        }

        private void OnBlockerIdle()
        {
            if (IsReady)
                Ready?.Invoke();
        }

        #endregion Operations

        #region Blocking and queues

        /// <summary>
        /// Makes this group block the other group.
        /// </summary>
        internal void Block(BaseScreenGroup group)
        {
            if (group == this)
                throw new ArgumentException("A group cannot block itself.", nameof(group));
            if (_blocked.Contains(group))
                return;
            _blocked.Add(group);
            group.AddBlocker(this);
        }

        private void AddBlocker(BaseScreenGroup blocker) => _blockers.Add(blocker);

        internal void AttachQueue(IScreenQueue queue) => _queues.Add(queue);

        #endregion Blocking and queues

        #region Destroy

        /// <summary>
        /// Marks the group as being destroyed and detaches the queues that target it. This happens before hiding,
        /// so the queues don't show their next screen once the group becomes ready.
        /// </summary>
        internal void BeginDestroy()
        {
            ThrowIfNotActive();
            _state = State.Destroying;

            using var _ = ListPool<IScreenQueue>.Get(out var queues);
            queues.AddRange(_queues);
            _queues.Clear();
            for (var i = 0; i < queues.Count; i++)
                queues[i].Detach();
        }

        /// <summary>
        /// Begins hiding all displayed screens of a group that is being destroyed, ignoring blocking.
        /// </summary>
        /// <returns>The operation, or null if the group is empty.</returns>
        internal ScreenOperation BeginDestroyHide() => Core.BeginHideAll(forDestroy: true);

        /// <summary>
        /// Unregisters the group from the groups it blocks and from the manager, and destroys its container.
        /// </summary>
        internal void FinishDestroy()
        {
            _state = State.Destroyed;
            Core.Clear();

            for (var i = 0; i < _blockers.Count; i++)
                _blockers[i]._blocked.Remove(this);
            _blockers.Clear();

            using (ListPool<BaseScreenGroup>.Get(out var blocked))
            {
                blocked.AddRange(_blocked);
                _blocked.Clear();
                for (var i = 0; i < blocked.Count; i++)
                    blocked[i]._blockers.Remove(this);
                // The blocked groups can become ready now.
                for (var i = 0; i < blocked.Count; i++)
                    blocked[i].OnBlockerIdle();
            }

            _manager.RemoveGroup(this);

            if (Container)
                Object.Destroy(Container.gameObject);
        }

        /// <summary>
        /// Destroys the group when its manager is disposed.
        /// </summary>
        internal abstract void DestroyOnDispose();

        #endregion Destroy

        #region Event raising

        private void RaiseBeforeLayerShow(BaseScreenLayer layer)
        {
            BeforeLayerShow?.Invoke(layer);
            _manager.RaiseBeforeLayerShow(layer, this);
        }

        private void RaiseAfterLayerShow(BaseScreenLayer layer)
        {
            AfterLayerShow?.Invoke(layer);
            _manager.RaiseAfterLayerShow(layer, this);
        }

        private void RaiseBeforeLayerHide(BaseScreenLayer layer)
        {
            BeforeLayerHide?.Invoke(layer);
            _manager.RaiseBeforeLayerHide(layer, this);
        }

        private void RaiseAfterLayerHide(BaseScreenLayer layer)
        {
            AfterLayerHide?.Invoke(layer);
            _manager.RaiseAfterLayerHide(layer, this);
        }

        private void RaiseBeforeScreenShow(BaseScreen screen)
        {
            BeforeScreenShow?.Invoke(screen);
            _manager.RaiseBeforeScreenShow(screen, this);
        }

        private void RaiseAfterScreenShow(BaseScreen screen)
        {
            AfterScreenShow?.Invoke(screen);
            _manager.RaiseAfterScreenShow(screen, this);
        }

        private void RaiseBeforeScreenHide(BaseScreen screen)
        {
            BeforeScreenHide?.Invoke(screen);
            _manager.RaiseBeforeScreenHide(screen, this);
        }

        private void RaiseAfterScreenHide(BaseScreen screen)
        {
            AfterScreenHide?.Invoke(screen);
            _manager.RaiseAfterScreenHide(screen, this);
        }

        #endregion Event raising
    }
}
