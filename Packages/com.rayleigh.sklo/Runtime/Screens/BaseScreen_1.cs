using System.Collections.Generic;
using Rayleigh.Sklo.Layers;
using UnityEngine;

namespace Rayleigh.Sklo.Screens
{
    public abstract class BaseScreen<TLayer> : BaseScreen where TLayer : BaseScreenLayer
    {
        internal override void Compose(LayerManager layerManager, ScreenOperation operation,
            List<PendingLayerArgs> pendingLayerArgs, RectTransform parent)
        {
            base.Compose(layerManager, operation, pendingLayerArgs, parent);
            OnCompose(new ScreenCompositor<TLayer>(layerManager, operation, pendingLayerArgs, parent));
        }

        /// <summary>
        /// Adds layers to the screen. The order in which layers are added is their z-order,
        /// the first added layer is at the back.
        /// </summary>
        protected abstract void OnCompose(ScreenCompositor<TLayer> compositor);
    }
}
