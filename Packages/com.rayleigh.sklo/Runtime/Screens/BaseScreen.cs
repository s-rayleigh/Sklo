using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Rayleigh.Sklo.Layers;
using Rayleigh.Sklo.ScreenGroups;
using UnityEngine;

namespace Rayleigh.Sklo.Screens
{
    public abstract class BaseScreen
    {
        /// <summary>
        /// Layers in the compositor's order, which is their z-order: back to front.
        /// A screen has at most one layer of each type.
        /// </summary>
        internal readonly List<BaseScreenLayer> OrderedLayers = new();

        /// <summary>
        /// Where the screen is in its lifetime.
        /// </summary>
        /// <remarks>
        /// Set by the screen group before any status change notification is sent.
        /// </remarks>
        public ScreenStatus Status { get; internal set; }

        /// <summary>
        /// The screen is showing, shown or hiding.
        /// </summary>
        public bool IsActive => Status is ScreenStatus.Showing or ScreenStatus.Shown or ScreenStatus.Hiding;

        /// <summary>
        /// Raised when <see cref="Status"/> changes, after <see cref="OnStatusChanged"/>. See
        /// <see cref="ScreenStatus"/> for when each status is set and how handlers affect the operation.
        /// </summary>
        public event Action<ScreenStatusChange> StatusChanged;

        /// <summary>
        /// Group the screen is displayed in, or null if the screen is not displayed.
        /// </summary>
        /// <remarks>
        /// Set when the screen starts to show and cleared when it has finished hiding.
        /// </remarks>
        [MaybeNull]
        public IScreenGroup Group => GroupInternal;

        [MaybeNull]
        internal BaseScreenGroup GroupInternal { get; set; }
        
        public RectTransform ParentContainer { get; internal set; }

        /// <summary>
        /// Layers of the screen, back to front.
        /// </summary>
        public IEnumerable<BaseScreenLayer> Layers => OrderedLayers;
        
        internal BaseScreen()
        {
        }

        internal virtual void Compose(LayerManager layerManager, ScreenOperation operation,
            List<PendingLayerArgs> pendingLayerArgs, RectTransform parent)
        {
            ParentContainer = parent;
        }

        /// <summary>
        /// Called when <see cref="Status"/> changes, after it is set and before <see cref="StatusChanged"/> is
        /// raised. See <see cref="ScreenStatus"/> for when each status is set and how an override affects the
        /// operation.
        /// </summary>
        protected virtual void OnStatusChanged(ScreenStatusChange change)
        {
        }

        /// <summary>
        /// Sets the status and notifies about the change.
        /// </summary>
        internal void ChangeStatus(ScreenStatus status)
        {
            var change = new ScreenStatusChange(this, Status, status);
            Status = status;
            NotifyStatusChanged(change);
        }

        /// <summary>
        /// Calls <see cref="OnStatusChanged"/> and raises <see cref="StatusChanged"/> for a status that is already set.
        /// </summary>
        internal void NotifyStatusChanged(in ScreenStatusChange change)
        {
            OnStatusChanged(change);
            StatusChanged?.Invoke(change);
        }

        /// <summary>
        /// Gets the layer of exactly the given type.
        /// </summary>
        /// <returns>The layer, or null if the screen has no layer of this type.</returns>
        [return: MaybeNull]
        protected T GetLayer<T>() where T : BaseScreenLayer => TryGetLayer<T>(out var layer) ? layer : null;

        /// <summary>
        /// Gets the layer of exactly the given type.
        /// </summary>
        protected bool TryGetLayer<T>([NotNullWhen(true)] out T layer) where T : BaseScreenLayer
        {
            // Screens have few layers, so a linear search is as fast as a dictionary.
            for (var i = 0; i < OrderedLayers.Count; i++)
            {
                if (OrderedLayers[i].GetType() == typeof(T))
                {
                    layer = (T)OrderedLayers[i];
                    return true;
                }
            }

            layer = null;
            return false;
        }

        /// <summary>
        /// Checks whether the other screen is the same as this one: it has the same type and, for screens with
        /// arguments, equal arguments.
        /// </summary>
        /// <remarks>
        /// Arguments are compared with <see cref="EqualityComparer{T}.Default"/>. Arguments of a reference type
        /// without value equality are compared by reference, so records or structs are recommended.
        /// </remarks>
        public bool SameAs([MaybeNull] BaseScreen other)
        {
            if (other is null || other.GetType() != GetType())
                return false;
            if (ReferenceEquals(other, this))
                return true;
            return this is not IScreenArgsReceiver receiver || receiver.ArgsEqual((IScreenArgsReceiver)other);
        }
        
        /// <summary>
        /// Throws if the screen is not in the <see cref="ScreenStatus.Shown"/> status.
        /// </summary>
        /// <remarks>
        /// Used to prevent hiding a screen that is not shown.
        /// </remarks>
        internal void ThrowIfNotShown()
        {
            if (Status is ScreenStatus.Shown)
                return;
            throw new InvalidOperationException(
                $"Cannot hide the screen because it is '{Status}'. " +
                $"Only a '{nameof(ScreenStatus.Shown)}' screen can be hidden.");
        }
    }
}
