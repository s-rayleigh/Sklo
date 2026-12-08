using Rayleigh.Sklo.ScreenGroups;
using Rayleigh.Sklo.ScreenManagers;
using Rayleigh.Sklo.Screens;

namespace Sklo.Examples
{
    /// <summary>
    /// Screen groups of the example, passed to the layers that show screens.
    /// </summary>
    public sealed class ExampleGroups
    {
        public ExampleGroups(ScreenManager manager)
        {
            Manager = manager;
            (Main, Modals, Overlays) = manager.AddDefaultGroups();
        }

        public ScreenManager Manager { get; }

        public SlotGroup<Screen> Main { get; }

        public StackGroup<Screen> Modals { get; }

        public SetGroup<Screen> Overlays { get; }
    }
}
