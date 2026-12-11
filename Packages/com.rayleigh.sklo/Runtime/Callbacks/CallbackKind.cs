namespace Rayleigh.Sklo.Callbacks
{
    /// <summary>
    /// A callback of a screen or layer: <c>OnShow</c>, <c>OnTransition</c> or <c>OnHide</c>.
    /// </summary>
    public enum CallbackKind
    {
        /// <summary>
        /// <c>OnShow</c> of the shown screen or of one of its layers that was not moved from a hidden screen.
        /// </summary>
        Show,

        /// <summary>
        /// <c>OnTransition</c> of a transitional layer moved to the shown screen. Screens have no such callback.
        /// </summary>
        Transition,

        /// <summary>
        /// <c>OnHide</c> of a hidden screen or of one of its layers that was not moved to the shown screen.
        /// </summary>
        Hide
    }
}
