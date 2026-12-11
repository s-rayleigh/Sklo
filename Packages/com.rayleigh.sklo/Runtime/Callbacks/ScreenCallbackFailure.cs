using System;
using Rayleigh.Sklo.ScreenGroups;
using Rayleigh.Sklo.Screens;

namespace Rayleigh.Sklo.Callbacks
{
    /// <summary>
    /// A callback of a screen that threw an exception.
    /// </summary>
    /// <remarks>
    /// Reported once the operation has ended, so a hidden screen no longer belongs to the group.
    /// </remarks>
    public readonly struct ScreenCallbackFailure
    {
        /// <summary>
        /// The callback that threw.
        /// </summary>
        public CallbackKind CallbackKind { get; }

        /// <summary>
        /// The group that ran the operation.
        /// </summary>
        public IScreenGroup ScreenGroup { get; }

        public BaseScreen Screen { get; }

        public Exception Exception { get; }

        internal ScreenCallbackFailure(CallbackKind callbackKind, IScreenGroup screenGroup, BaseScreen screen,
            Exception exception)
        {
            CallbackKind = callbackKind;
            ScreenGroup = screenGroup;
            Screen = screen;
            Exception = exception;
        }
    }
}
