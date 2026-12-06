using System;
using System.Collections.Generic;
using Rayleigh.Sklo.Layers;
using Rayleigh.Sklo.LayerViews;
using Rayleigh.Sklo.LayerViews.Providers;
using UnityEngine;

namespace Rayleigh.Sklo
{
    /// <summary>
    /// Creates and releases layers of a single screen group.
    /// </summary>
    internal sealed class LayerManager
    {
        private readonly ILayerViewProvider _viewProvider;

        public LayerManager(ILayerViewProvider viewProvider)
        {
            _viewProvider = viewProvider ?? throw new ArgumentNullException(nameof(viewProvider));
        }

        /// <summary>
        /// Gets a layer for a screen that is being composed.
        /// </summary>
        /// <param name="key">Key of the layer.</param>
        /// <param name="returnedLayers">
        /// Layers returned by the screens hidden in the same operation. A matching transitional layer is taken
        /// from this collection instead of creating a new one.
        /// </param>
        /// <param name="parent">Container of the screen's layer views.</param>
        /// <param name="reused">Whether a returned transitional layer was reused.</param>
        public BaseScreenLayer Get<T>(object key, List<BaseScreenLayer> returnedLayers, RectTransform parent,
            out bool reused) where T : BaseScreenLayer, new()
        {
            if (TryConsumeTransitionalLayer(typeof(T), key, returnedLayers, out var layer))
            {
                reused = true;
                return layer;
            }

            reused = false;
            layer = new T();
            layer.Key = key;

            var viewType = layer.ViewType;
            var view = _viewProvider.Get(new LayerViewRequest(viewType, key), parent);

            if (view is null)
            {
                throw new KeyNotFoundException(
                    $"No view of type '{viewType.Name}' found for a layer type '{typeof(T).Name}' and key '{key}'.");
            }

            if (!viewType.IsInstanceOfType(view))
            {
                throw new InvalidOperationException($"Layer view provider returned view type '{view.GetType().Name}'" +
                                                    $" instead of requested '{viewType.Name} type.");
            }

            var viewTransform = view.transform;

            // Set the parent if provider ignored the "parent" argument.
            // The sibling order is applied by the group once the screen is composed.
            if (viewTransform.parent != parent)
                viewTransform.SetParent(parent, false);

            // Cross-link the layer and view.
            layer.View = view;
            view.Layer = layer;

            return layer;
        }

        /// <summary>
        /// Releases all layers in the collection and clears it.
        /// </summary>
        public void ReleaseAll(List<BaseScreenLayer> layers)
        {
            for (var i = 0; i < layers.Count; i++)
                Release(layers[i]);
            layers.Clear();
        }

        public void Release(BaseScreenLayer layer)
        {
            if (layer.View is not null)
            {
                layer.View.Layer = null;
                _viewProvider.Release(layer.View);
            }

            layer.View = null;
            layer.Key = null;
            layer.Screen = null;
        }

        private static bool TryConsumeTransitionalLayer(Type layerType, object key,
            List<BaseScreenLayer> returnedLayers, out BaseScreenLayer layer)
        {
            if (returnedLayers is not null)
            {
                for (var i = 0; i < returnedLayers.Count; i++)
                {
                    var returnedLayer = returnedLayers[i];

                    if (!returnedLayer.Transitional || returnedLayer.GetType() != layerType)
                        continue;

                    if (!EqualityComparer<object>.Default.Equals(returnedLayer.Key, key))
                        continue;

                    // "Consume" the layer. Keep the order of the rest, they are hidden in that order.
                    returnedLayers.RemoveAt(i);

                    layer = returnedLayer;
                    return true;
                }
            }

            layer = null;
            return false;
        }
    }
}
