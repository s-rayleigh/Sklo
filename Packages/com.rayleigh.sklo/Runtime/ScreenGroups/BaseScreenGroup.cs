using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using Rayleigh.Sklo.Callbacks;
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

        /// <summary>
        /// Raised for each screen callback of an operation that threw, once the operation has ended and before
        /// the group's queues and the groups it blocks are notified. The caller of the operation still gets
        /// an exception.
        /// </summary>
        /// <remarks>
        /// An <see cref="OperationCanceledException"/> thrown after the callback's token was canceled is not
        /// reported. An exception thrown by a handler is rethrown to the caller of the operation.
        /// </remarks>
        public event Action<ScreenCallbackFailure> ScreenCallbackFailed;

        /// <summary>
        /// Raised for each layer callback of an operation that threw, the same way as
        /// <see cref="ScreenCallbackFailed"/>.
        /// </summary>
        public event Action<LayerCallbackFailure> LayerCallbackFailed;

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

            // A handler that throws aborts the operation, and the screen becomes discarded.
            screen.ChangeStatus(ScreenStatus.Showing);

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

        /// <param name="operation">The operation.</param>
        /// <param name="screen">The screen to hide. It must be <see cref="ScreenStatus.Shown"/>.</param>
        /// <param name="finalStatus">The status the screen gets when the operation ends.</param>
        internal void BeginHideScreenInternal(ScreenOperation operation, BaseScreen screen, ScreenStatus finalStatus)
        {
            operation.HiddenScreens.Add((screen, finalStatus));

            // The method can be used multiple times during the same operation, so we store the index of the first
            // layer for which to raise the BeforeLayerHide event.
            var firstLayerIndex = operation.HiddenLayers.Count;
            
            foreach (var layer in screen.OrderedLayers)
            {
                operation.HiddenLayers.Add(layer);
                // Return layers to the operation, so transitional ones can be reused by the next screen.
                operation.ReturnedLayers.Add(layer);
            }

            screen.OrderedLayers.Clear();

            // The layers already belong to the operation, so they are released if a handler aborts it.
            screen.ChangeStatus(ScreenStatus.Hiding);

            for (var i = firstLayerIndex; i < operation.HiddenLayers.Count; i++)
                RaiseBeforeLayerHide(operation.HiddenLayers[i]);

            RaiseBeforeScreenHide(screen);
        }

        /// <summary>
        /// Raises the layer "after" events, releases layers that were not reused, ends the operation, sets and
        /// notifies the final statuses of its screens, raises the screen "after" events and reports the failed
        /// callbacks. Then throws the first exception of a failed callback or a handler, or, if there is none,
        /// the first <see cref="OperationCanceledException"/>.
        /// </summary>
        /// <remarks>
        /// The callbacks must have finished and stored their exceptions in the operation.
        /// </remarks>
        internal void EndOperation(ScreenOperation operation)
        {
            Exception afterEventError = null;
            
            try
            {
                RaiseAfterLayerEvents(operation);
            }
            catch (Exception exception)
            {
                afterEventError = exception;
            }

            operation.TakeCallbackExceptions(out var failures, out var cancellation);
            
            try
            {
                var (completionError, handlerError) = CompleteOperation(operation, failures, false);
                afterEventError ??= completionError;

                Exception error = null;
                if (failures is not null)
                {
                    for (var i = 0; i < failures.Count; i++)
                        PreferFailure(ref error, failures[i].Exception);
                }

                PreferFailure(ref error, cancellation);
                PreferFailure(ref error, afterEventError);
                PreferFailure(ref error, handlerError);

                if (error is not null)
                    ExceptionDispatchInfo.Capture(error).Throw();
            }
            finally
            {
                if (failures is not null)
                    ListPool<(OperationCallback, Exception)>.Release(failures);
            }
        }

        /// <summary>
        /// Keeps the first exception, unless it is an <see cref="OperationCanceledException"/> and the candidate
        /// is not: any other exception takes priority over a cancellation.
        /// </summary>
        private static void PreferFailure(ref Exception error, Exception candidate)
        {
            if (candidate is null)
                return;
            if (error is null || (error is OperationCanceledException && candidate is not OperationCanceledException))
                error = candidate;
        }

        /// <summary>
        /// Raises the "after" events of the layers. They are raised before the hidden layers are released,
        /// while the operation is still in progress.
        /// </summary>
        private void RaiseAfterLayerEvents(ScreenOperation operation)
        {
            if (operation.ShownScreen is not null)
            {
                for (var i = 0; i < operation.ShownLayers.Count; i++)
                    RaiseAfterLayerShow(operation.ShownLayers[i]);
            }

            for (var i = 0; i < operation.HiddenLayers.Count; i++)
                RaiseAfterLayerHide(operation.HiddenLayers[i]);
        }

        /// <summary>
        /// Raises the "after" events of the screens once the operation has ended.
        /// </summary>
        private void RaiseAfterScreenEvents(BaseScreen shownScreen, List<BaseScreen> hiddenScreens)
        {
            if (shownScreen is not null)
                RaiseAfterScreenShow(shownScreen);
            for (var i = 0; i < hiddenScreens.Count; i++)
                RaiseAfterScreenHide(hiddenScreens[i]);
        }

        /// <summary>
        /// Ends an operation whose Begin failed. Releases the layers of the screen that failed to show
        /// together with the returned layers, without raising "after" events. The screen that failed to show
        /// becomes <see cref="ScreenStatus.Discarded"/>, and the hidden screens get their final statuses.
        /// </summary>
        /// <remarks>
        /// The caller rethrows the exception that made Begin fail, so exceptions of the status handlers are
        /// dropped, the same way an exception of a lower priority is dropped by <see cref="EndOperation"/>.
        /// </remarks>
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

                operation.ShownScreen = null;
                operation.DiscardedScreens.Add(shownScreen);
            }

            CompleteOperation(operation, null, true);
        }

        /// <summary>
        /// Releases the operation's layers and containers and ends it. Then sets and notifies the final statuses
        /// of its screens, raises the screen "after" events unless the operation was aborted, and reports the
        /// failed callbacks, before notifying that the operation has ended.
        /// </summary>
        /// <param name="operation">The operation. It is released to the pool.</param>
        /// <param name="failures">Failed callbacks taken from the operation, or null.</param>
        /// <param name="aborted">Whether the Begin of the operation failed.</param>
        /// <returns>
        /// The first exception thrown by a status handler or a handler of the screen "after" events, and the first
        /// exception thrown by a handler of the failure events, or nulls.
        /// </returns>
        private (Exception AfterError, Exception HandlerError) CompleteOperation(ScreenOperation operation,
            List<(OperationCallback Callback, Exception Exception)> failures, bool aborted)
        {
            // The operation is released to the pool before the operation counter is decremented, so everything
            // used after that is copied out of it first.
            using var _1 = ListPool<ScreenStatusChange>.Get(out var statusChanges);
            using var _2 = ListPool<BaseScreen>.Get(out var hiddenScreens);
            CollectStatusChanges(operation, statusChanges);
            var shownScreen = operation.ShownScreen;
            
            if (!aborted)
            {
                for (var i = 0; i < operation.HiddenScreens.Count; i++)
                    hiddenScreens.Add(operation.HiddenScreens[i].Screen);
            }

            Exception afterError = null, handlerError = null;
            
            try
            {
                LayerManager.ReleaseAll(operation.ReturnedLayers);

                for (var i = 0; i < operation.HiddenScreens.Count; i++)
                {
                    var screen = operation.HiddenScreens[i].Screen;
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

                // The operation has ended, so handlers can start the next one. For example, to show the next screen
                // or to hide a broken one. Queues and blocked groups are notified after them.
                ApplyStatusChanges(statusChanges);
                afterError = NotifyStatusChanges(statusChanges);

                if (!aborted)
                {
                    try
                    {
                        RaiseAfterScreenEvents(shownScreen, hiddenScreens);
                    }
                    catch (Exception exception)
                    {
                        afterError ??= exception;
                    }
                }

                if (failures is not null)
                    handlerError = RaiseCallbackFailed(failures);
                OnOperationEnded();
            }

            return (afterError, handlerError);
        }

        /// <summary>
        /// Adds the final status of each screen of the operation in the order they are notified: the shown screen,
        /// the hidden screens and then the discarded screens. An operation only finishes the transitions it started.
        /// </summary>
        private static void CollectStatusChanges(ScreenOperation operation, List<ScreenStatusChange> changes)
        {
            if (operation.ShownScreen?.Status is ScreenStatus.Showing)
                changes.Add(new ScreenStatusChange(operation.ShownScreen, ScreenStatus.Showing, ScreenStatus.Shown));

            for (var i = 0; i < operation.HiddenScreens.Count; i++)
            {
                var (screen, finalStatus) = operation.HiddenScreens[i];
                if (screen.Status is ScreenStatus.Hiding)
                    changes.Add(new ScreenStatusChange(screen, ScreenStatus.Hiding, finalStatus));
            }

            for (var i = 0; i < operation.DiscardedScreens.Count; i++)
            {
                var screen = operation.DiscardedScreens[i];
                if (screen.Status is not ScreenStatus.Discarded)
                    changes.Add(new ScreenStatusChange(screen, screen.Status, ScreenStatus.Discarded));
            }
        }

        /// <summary>
        /// Sets the statuses before any of them is notified. A change whose screen is no longer in its previous
        /// status is removed, so a screen is never moved out of a status it is not in.
        /// </summary>
        private static void ApplyStatusChanges(List<ScreenStatusChange> changes)
        {
            var count = 0;
            for (var i = 0; i < changes.Count; i++)
            {
                var change = changes[i];
                if (change.Screen.Status != change.Previous)
                    continue;
                change.Screen.Status = change.Current;
                changes[count++] = change;
            }

            changes.RemoveRange(count, changes.Count - count);
        }

        /// <summary>
        /// Notifies each change, even after a handler throws.
        /// </summary>
        /// <returns>The first exception thrown by a handler, or null.</returns>
        private static Exception NotifyStatusChanges(List<ScreenStatusChange> changes)
        {
            Exception error = null;
            
            for (var i = 0; i < changes.Count; i++)
            {
                try
                {
                    changes[i].Screen.NotifyStatusChanged(changes[i]);
                }
                catch (Exception exception)
                {
                    error ??= exception;
                }
            }

            return error;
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
        /// Screens left in the group's state, such as a slot's history, become <see cref="ScreenStatus.Discarded"/>
        /// and are notified once the group is destroyed.
        /// </summary>
        /// <returns>
        /// The first exception thrown by a status handler, or null. The caller rethrows it, unless the hide
        /// operation of the destroy failed.
        /// </returns>
        internal Exception FinishDestroy()
        {
            _state = State.Destroyed;

            using var _1 = ListPool<BaseScreen>.Get(out var discarded);
            using var _2 = ListPool<ScreenStatusChange>.Get(out var statusChanges);
            
            Core.Clear(discarded);
            
            for (var i = 0; i < discarded.Count; i++)
            {
                var screen = discarded[i];
                if (screen.Status is not ScreenStatus.Discarded)
                    statusChanges.Add(new ScreenStatusChange(screen, screen.Status, ScreenStatus.Discarded));
            }

            ApplyStatusChanges(statusChanges);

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

            return NotifyStatusChanges(statusChanges);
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

        /// <summary>
        /// Raises the failure events of the group and then of the manager for each failure. A handler that
        /// throws skips the remaining handlers of the same event, as with any multicast delegate, but not the
        /// other events: each event is raised in its own <c>try</c> block.
        /// </summary>
        /// <returns>The first exception thrown by a handler, or null.</returns>
        private Exception RaiseCallbackFailed(List<(OperationCallback Callback, Exception Exception)> failures)
        {
            Exception handlerError = null;
            for (var i = 0; i < failures.Count; i++)
            {
                var (callback, exception) = failures[i];
                if (callback.Layer is not null)
                {
                    var failure = new LayerCallbackFailure(callback.Kind, this, callback.Layer, exception);
                    try
                    {
                        LayerCallbackFailed?.Invoke(failure);
                    }
                    catch (Exception handlerException)
                    {
                        handlerError ??= handlerException;
                    }

                    try
                    {
                        _manager.RaiseLayerCallbackFailed(failure);
                    }
                    catch (Exception handlerException)
                    {
                        handlerError ??= handlerException;
                    }
                }
                else
                {
                    var failure = new ScreenCallbackFailure(callback.Kind, this, callback.Screen, exception);
                    try
                    {
                        ScreenCallbackFailed?.Invoke(failure);
                    }
                    catch (Exception handlerException)
                    {
                        handlerError ??= handlerException;
                    }

                    try
                    {
                        _manager.RaiseScreenCallbackFailed(failure);
                    }
                    catch (Exception handlerException)
                    {
                        handlerError ??= handlerException;
                    }
                }
            }

            return handlerError;
        }

        #endregion Event raising
    }
}
