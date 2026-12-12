namespace Rayleigh.Sklo.Screens
{
    /// <summary>
    /// A single transition of a screen from one status to another.
    /// </summary>
    /// <remarks>
    /// The <c>Deconstruct</c> overloads allow positional patterns. A single value in parentheses is a parenthesized
    /// pattern, so the one-value form needs the type name: <c>case ScreenStatusChange(ScreenStatus.Shown):</c>.
    /// </remarks>
    public readonly struct ScreenStatusChange
    {
        /// <summary>
        /// The screen whose status changed.
        /// </summary>
        public BaseScreen Screen { get; }

        /// <summary>
        /// The status before the change.
        /// </summary>
        public ScreenStatus Previous { get; }

        /// <summary>
        /// The status after the change. A handler that started another operation can see the screen in a later
        /// status: <see cref="BaseScreen.Status"/> is always the current one.
        /// </summary>
        public ScreenStatus Current { get; }

        public ScreenStatusChange(BaseScreen screen, ScreenStatus previous, ScreenStatus current)
        {
            Screen = screen;
            Previous = previous;
            Current = current;
        }

        public void Deconstruct(out BaseScreen screen, out ScreenStatus previous, out ScreenStatus current)
        {
            screen = Screen;
            previous = Previous;
            current = Current;
        }

        public void Deconstruct(out ScreenStatus previous, out ScreenStatus current)
        {
            previous = Previous;
            current = Current;
        }

        public void Deconstruct(out ScreenStatus current) => current = Current;

        public override string ToString() => $"{Screen}: {Previous} -> {Current}";
    }
}
