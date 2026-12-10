// Generated from Runtime/Async/Tasks/AsyncScreenManagerExtensions.cs by Tools/sync-flavours.sh.
// Edit that file and rerun the script instead of this one.

using System;

namespace Rayleigh.Sklo.Async.Awaitables
{
    public static class AsyncScreenManagerExtensions
    {
        /// <summary>
        /// Adds the groups of the 0.4 screen manager: a main slot, a modal stack that blocks it, and an overlay
        /// set. They are drawn in this order: overlays above modals, and modals above the main screen.
        /// </summary>
        public static AsyncDefaultScreenGroups AddDefaultGroups(this AsyncScreenManager manager)
        {
            if (manager is null)
                throw new ArgumentNullException(nameof(manager));

            var main = manager.AddSlot();
            var modals = manager.AddStack(blocks: new[] { main });
            var overlays = manager.AddSet();
            return new AsyncDefaultScreenGroups(main, modals, overlays);
        }
    }
}
