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
        internal readonly Dictionary<Type, BaseScreenLayer> InternalLayers = new();
        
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

        public IEnumerable<BaseScreenLayer> Layers => InternalLayers.Values; 
        
        internal BaseScreen()
        {
        }

        internal virtual void Compose(LayerManager layerManager, ScreenOperation operation,
            List<PendingLayerArgs> pendingLayerArgs, RectTransform parent)
        {
            ParentContainer = parent;
        }
        
        [return: MaybeNull]
        protected T GetLayer<T>() where T : BaseScreenLayer => (T)InternalLayers.GetValueOrDefault(typeof(T));
        
        protected bool TryGetLayer<T>([NotNullWhen(true)] out T layer) where T : BaseScreenLayer
        {
            var result = InternalLayers.TryGetValue(typeof(T), out var value);
            layer = (T)value;
            return result;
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
