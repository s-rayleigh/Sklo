using System;

namespace Rayleigh.Sklo.ScreenManagers
{
    public static class ScreenManagerExtensions
    {
        /// <summary>
        /// Adds the groups of the 0.4 screen manager: a main slot, a modal stack that blocks it, and an overlay
        /// set. They are drawn in this order: overlays above modals, and modals above the main screen.
        /// </summary>
        public static DefaultScreenGroups AddDefaultGroups(this ScreenManager manager)
        {
            if (manager is null)
                throw new ArgumentNullException(nameof(manager));

            var main = manager.AddSlot();
            var modals = manager.AddStack(blocks: new[] { main });
            var overlays = manager.AddSet();
            return new DefaultScreenGroups(main, modals, overlays);
        }
    }
}
