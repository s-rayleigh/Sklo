using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using Rayleigh.Sklo.Callbacks;
using Rayleigh.Sklo.Layers;
using Rayleigh.Sklo.LayerViews.Providers;
using Rayleigh.Sklo.ScreenGroups;
using Rayleigh.Sklo.ScreenGroups.Queues;
using Rayleigh.Sklo.Screens;
using UnityEngine;
using UnityEngine.Pool;

namespace Rayleigh.Sklo.ScreenManagers
{
    /// <summary>
    /// Creates screen groups and keeps them in z-order. Screens are shown and hidden through the groups.
    /// </summary>
    public abstract class BaseScreenManager : IDisposable
    {
        /// <summary>
        /// Groups in z-order, back to front. Matches the order of their containers.
        /// </summary>
        private readonly List<BaseScreenGroup> _groups = new();

        private bool _disposed;

        /// <summary>
        /// Default layer view provider of the groups.
        /// </summary>
        internal ILayerViewProvider LayerViewProvider { get; }

        /// <summary>
        /// Parent of the group containers.
        /// </summary>
        internal RectTransform ViewsParent { get; }

        /// <summary>
        /// Groups in z-order, back to front.
        /// </summary>
        public IReadOnlyList<IScreenGroup> Groups => _groups;

        /// <summary>
        /// All displayed screens of all groups, in z-order.
        /// </summary>
        public IEnumerable<BaseScreen> DisplayedScreens
        {
            get
            {
                for (var i = 0; i < _groups.Count; i++)
                {
                    var screens = _groups[i].Screens;
                    for (var j = 0; j < screens.Count; j++)
                        yield return screens[j];
                }
            }
        }

        #region Events

        public event Action<BaseScreenLayer, IScreenGroup> BeforeLayerShow;
        public event Action<BaseScreenLayer, IScreenGroup> AfterLayerShow;
        public event Action<BaseScreenLayer, IScreenGroup> BeforeLayerHide;
        public event Action<BaseScreenLayer, IScreenGroup> AfterLayerHide;
        public event Action<BaseScreen, IScreenGroup> BeforeScreenShow;
        public event Action<BaseScreen, IScreenGroup> AfterScreenShow;
        public event Action<BaseScreen, IScreenGroup> BeforeScreenHide;
        public event Action<BaseScreen, IScreenGroup> AfterScreenHide;

        /// <summary>
        /// Raised for each screen callback that threw in any group of the manager, right after the group's own
        /// <see cref="IScreenGroup.ScreenCallbackFailed"/>.
        /// </summary>
        /// <remarks>
        /// The caller of the operation still gets an exception. An exception thrown by a handler is rethrown to
        /// that caller as well.
        /// </remarks>
        public event Action<ScreenCallbackFailure> ScreenCallbackFailed;

        /// <summary>
        /// Raised for each layer callback that threw in any group of the manager, right after the group's own
        /// <see cref="IScreenGroup.LayerCallbackFailed"/>.
        /// </summary>
        /// <remarks><inheritdoc cref="ScreenCallbackFailed" path="/remarks"/></remarks>
        public event Action<LayerCallbackFailure> LayerCallbackFailed;

        internal void RaiseBeforeLayerShow(BaseScreenLayer layer, IScreenGroup group) =>
            BeforeLayerShow?.Invoke(layer, group);

        internal void RaiseAfterLayerShow(BaseScreenLayer layer, IScreenGroup group) =>
            AfterLayerShow?.Invoke(layer, group);

        internal void RaiseBeforeLayerHide(BaseScreenLayer layer, IScreenGroup group) =>
            BeforeLayerHide?.Invoke(layer, group);

        internal void RaiseAfterLayerHide(BaseScreenLayer layer, IScreenGroup group) =>
            AfterLayerHide?.Invoke(layer, group);

        internal void RaiseBeforeScreenShow(BaseScreen screen, IScreenGroup group) =>
            BeforeScreenShow?.Invoke(screen, group);

        internal void RaiseAfterScreenShow(BaseScreen screen, IScreenGroup group) =>
            AfterScreenShow?.Invoke(screen, group);

        internal void RaiseBeforeScreenHide(BaseScreen screen, IScreenGroup group) =>
            BeforeScreenHide?.Invoke(screen, group);

        internal void RaiseAfterScreenHide(BaseScreen screen, IScreenGroup group) =>
            AfterScreenHide?.Invoke(screen, group);

        internal void RaiseScreenCallbackFailed(ScreenCallbackFailure failure) =>
            ScreenCallbackFailed?.Invoke(failure);

        internal void RaiseLayerCallbackFailed(LayerCallbackFailure failure) =>
            LayerCallbackFailed?.Invoke(failure);

        #endregion Events

        protected BaseScreenManager(ILayerViewProvider layerViewProvider, RectTransform viewsParent)
        {
            LayerViewProvider = layerViewProvider ?? throw new ArgumentNullException(nameof(layerViewProvider));
            ViewsParent = viewsParent ?? throw new ArgumentNullException(nameof(viewsParent));
        }

        /// <summary>
        /// Creates a group, places it in z-order and registers the groups it blocks.
        /// Arguments are validated before the group and its container are created.
        /// </summary>
        internal TGroup AddGroup<TGroup>(Func<TGroup> factory, GroupOrderingOptions ordering,
            IEnumerable<BaseScreenGroup> blocks) where TGroup : BaseScreenGroup
        {
            ThrowIfDisposed();

            var index = GetInsertIndex(ordering);

            using var _ = ListPool<BaseScreenGroup>.Get(out var blockedGroups);
            if (blocks is not null)
            {
                foreach (var blocked in blocks)
                {
                    if (blocked is null)
                        throw new ArgumentNullException(nameof(blocks), "Blocked groups must not be null.");
                    ThrowIfNotOwnGroup(blocked, nameof(blocks));
                    blockedGroups.Add(blocked);
                }
            }

            var group = factory();
            _groups.Insert(index, group);
            ApplySiblingOrder(group, index);

            for (var i = 0; i < blockedGroups.Count; i++)
                group.Block(blockedGroups[i]);

            return group;
        }

        internal ScreenQueue<TScreen> AddQueueInternal<TScreen>(IScreenQueueTarget<TScreen> target)
            where TScreen : BaseScreen
        {
            ThrowIfDisposed();
            if (target is null)
                throw new ArgumentNullException(nameof(target));

            // Only groups implement the interface.
            var group = (BaseScreenGroup)target;
            ThrowIfNotOwnGroup(group, nameof(target));

            var queue = new ScreenQueue<TScreen>(target);
            group.AttachQueue(queue);
            return queue;
        }

        internal void RemoveGroup(BaseScreenGroup group) => _groups.Remove(group);

        private int GetInsertIndex(GroupOrderingOptions ordering)
        {
            switch (ordering.Type)
            {
                case GroupOrderingType.Last:
                    return _groups.Count;
                case GroupOrderingType.First:
                    return 0;
                case GroupOrderingType.Before:
                case GroupOrderingType.After:
                    var relative = ordering.RelativeGroup;
                    if (relative is null)
                        throw new ArgumentNullException(nameof(ordering), "Relative group must be set.");
                    ThrowIfNotOwnGroup(relative, nameof(ordering));
                    var index = _groups.IndexOf(relative);
                    return ordering.Type is GroupOrderingType.Before ? index : index + 1;
                default:
                    throw new ArgumentOutOfRangeException(nameof(ordering), ordering.Type,
                        "Specify a valid ordering type.");
            }
        }

        /// <summary>
        /// Places the container of a group next to the containers of its neighbours in the list.
        /// </summary>
        private void ApplySiblingOrder(BaseScreenGroup group, int index)
        {
            var container = group.Container;
            if (index + 1 < _groups.Count)
                container.SetSiblingIndex(_groups[index + 1].Container.GetSiblingIndex());
            else if (index > 0)
                container.SetSiblingIndex(_groups[index - 1].Container.GetSiblingIndex() + 1);
            else
                container.SetAsLastSibling();
        }

        private void ThrowIfNotOwnGroup(BaseScreenGroup group, string paramName)
        {
            if (group.Manager != this)
                throw new ArgumentException("The group belongs to another screen manager.", paramName);
            if (!group.IsActive)
                throw new ArgumentException("The group is destroyed.", paramName);
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
                throw new ObjectDisposedException(GetType().Name);
        }

        /// <summary>
        /// Destroys all groups, from the front to the back.
        /// </summary>
        /// <remarks>
        /// Synchronous groups can't be destroyed while an operation is in progress, the exception is rethrown after
        /// the other groups are destroyed. Asynchronous groups finish destroying asynchronously, with the callbacks
        /// of the operations canceled.
        /// </remarks>
        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;

            List<Exception> exceptions = null;
            using (ListPool<BaseScreenGroup>.Get(out var groups))
            {
                groups.AddRange(_groups);
                for (var i = groups.Count - 1; i >= 0; i--)
                {
                    try
                    {
                        groups[i].DestroyOnDispose();
                    }
                    catch (Exception exception)
                    {
                        (exceptions ??= new List<Exception>()).Add(exception);
                    }
                }
            }

            if (exceptions is null)
                return;
            if (exceptions.Count == 1)
                ExceptionDispatchInfo.Capture(exceptions[0]).Throw();
            throw new AggregateException(exceptions);
        }
    }
}
