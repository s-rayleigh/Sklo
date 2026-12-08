using System;
using System.Collections.Generic;
using Rayleigh.Sklo.Layers;
using UnityEngine;

namespace Rayleigh.Sklo
{
    /// <summary>
    /// Adds layers to a screen that is being composed.
    /// </summary>
    /// <remarks>
    /// The order in which layers are added is their z-order: the first added layer is at the back.
    /// This includes transitional layers reused from the previous screen.
    /// </remarks>
    public sealed class ScreenCompositor<TLayer> where TLayer : BaseScreenLayer
    {
        private readonly LayerManager _layerManager;
        private readonly ScreenOperation _operation;
        private readonly List<PendingLayerArgs> _pendingArgs;
        private readonly RectTransform _parent;

        internal ScreenCompositor(LayerManager layerManager, ScreenOperation operation,
            List<PendingLayerArgs> pendingArgs, RectTransform parent)
        {
            _layerManager = layerManager;
            _operation = operation;
            _pendingArgs = pendingArgs;
            _parent = parent;
        }

        public void AddLayer<T>(object key = null) where T : TLayer, new()
        {
            // Check before getting the layer, so a view isn't created for a layer that can't be added.
            if (LayerArgsInfo<T>.RequiresArgs)
            {
                throw new InvalidOperationException(
                    $"Layer '{typeof(T).Name}' requires arguments. Add it with an overload that accepts arguments.");
            }

            Add<T>(key);
        }

        /// <summary>
        /// Adds a layer with arguments. The arguments are applied once the layer is initialized,
        /// before it is shown or transitioned.
        /// </summary>
        public void AddLayer<T, TArgs>(TArgs args, object key = null) where T : TLayer, ILayerWithArgs<TArgs>, new()
        {
            var layer = Add<T>(key);
            _pendingArgs.Add(PendingLayerArgs<TArgs>.Get((T)layer, args));
        }

        private BaseScreenLayer Add<T>(object key) where T : TLayer, new()
        {
            // Check before getting the layer, so a view isn't created for a duplicate.
            var shownLayers = _operation.ShownLayers;
            for (var i = 0; i < shownLayers.Count; i++)
            {
                if (shownLayers[i].GetType() == typeof(T))
                {
                    throw new InvalidOperationException(
                        $"Layer '{typeof(T).Name}' is already added. A screen can have only one layer of each type.");
                }
            }

            var layer = _layerManager.Get<T>(key, _operation.ReturnedLayers, _parent, out var reused);
            _operation.ShownLayers.Add(layer);
            if (reused)
                _operation.TransitionalLayers.Add(layer);
            return layer;
        }
    }
}
