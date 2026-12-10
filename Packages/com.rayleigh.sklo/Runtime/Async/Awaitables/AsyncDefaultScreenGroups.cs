// Generated from Runtime/Async/Tasks/AsyncDefaultScreenGroups.cs by Tools/sync-flavours.sh.
// Edit that file and rerun the script instead of this one.

namespace Rayleigh.Sklo.Async.Awaitables
{
    /// <summary>
    /// Groups created by <see cref="AsyncScreenManagerExtensions.AddDefaultGroups"/>.
    /// </summary>
    public readonly struct AsyncDefaultScreenGroups
    {
        /// <summary>
        /// Slot for the main screens, at the back.
        /// </summary>
        public AsyncSlotGroup<AsyncScreen> Main { get; }

        /// <summary>
        /// Stack for the modal screens, above the main screens. Blocks <see cref="Main"/>.
        /// </summary>
        public AsyncStackGroup<AsyncScreen> Modals { get; }

        /// <summary>
        /// Set for the overlay screens, in front.
        /// </summary>
        public AsyncSetGroup<AsyncScreen> Overlays { get; }

        internal AsyncDefaultScreenGroups(AsyncSlotGroup<AsyncScreen> main, AsyncStackGroup<AsyncScreen> modals,
            AsyncSetGroup<AsyncScreen> overlays)
        {
            Main = main;
            Modals = modals;
            Overlays = overlays;
        }

        public void Deconstruct(out AsyncSlotGroup<AsyncScreen> main, out AsyncStackGroup<AsyncScreen> modals,
            out AsyncSetGroup<AsyncScreen> overlays)
        {
            main = Main;
            modals = Modals;
            overlays = Overlays;
        }
    }
}
