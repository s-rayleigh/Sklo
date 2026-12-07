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
        
        public bool Displayed { get; protected set; }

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
        
        public bool Destroyed { get; private set; }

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
    }
}
