using System;
using Rayleigh.Sklo.Layers;
using Rayleigh.Sklo.ScreenGroups;

namespace Rayleigh.Sklo.Callbacks
{
    /// <summary>
    /// A callback of a layer that threw an exception.
    /// </summary>
    /// <remarks>
    /// Reported once the operation has ended, so a layer that was hidden is already released: it has no view
    /// and no screen.
    /// </remarks>
    public readonly struct LayerCallbackFailure
    {
        /// <summary>
        /// The callback that threw.
        /// </summary>
        public CallbackKind CallbackKind { get; }

        /// <summary>
        /// The group that ran the operation.
        /// </summary>
        public IScreenGroup ScreenGroup { get; }

        public BaseScreenLayer Layer { get; }

        public Exception Exception { get; }

        internal LayerCallbackFailure(CallbackKind callbackKind, IScreenGroup screenGroup, BaseScreenLayer layer,
            Exception exception)
        {
            CallbackKind = callbackKind;
            ScreenGroup = screenGroup;
            Layer = layer;
            Exception = exception;
        }
    }
}
