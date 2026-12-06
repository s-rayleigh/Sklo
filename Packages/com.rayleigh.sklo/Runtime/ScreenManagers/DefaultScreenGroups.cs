using Rayleigh.Sklo.ScreenGroups;
using Screen = Rayleigh.Sklo.Screens.Screen;

namespace Rayleigh.Sklo.ScreenManagers
{
    /// <summary>
    /// Groups created by <see cref="ScreenManagerExtensions.AddDefaultGroups"/>.
    /// </summary>
    public readonly struct DefaultScreenGroups
    {
        /// <summary>
        /// Slot for the main screens, at the back.
        /// </summary>
        public SlotGroup<Screen> Main { get; }

        /// <summary>
        /// Stack for the modal screens, above the main screens. Blocks <see cref="Main"/>.
        /// </summary>
        public StackGroup<Screen> Modals { get; }

        /// <summary>
        /// Set for the overlay screens, in front.
        /// </summary>
        public SetGroup<Screen> Overlays { get; }

        internal DefaultScreenGroups(SlotGroup<Screen> main, StackGroup<Screen> modals, SetGroup<Screen> overlays)
        {
            Main = main;
            Modals = modals;
            Overlays = overlays;
        }

        public void Deconstruct(out SlotGroup<Screen> main, out StackGroup<Screen> modals,
            out SetGroup<Screen> overlays)
        {
            main = Main;
            modals = Modals;
            overlays = Overlays;
        }
    }
}
