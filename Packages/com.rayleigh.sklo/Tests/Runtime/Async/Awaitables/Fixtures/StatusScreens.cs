// Generated from Tests/Runtime/Async/Tasks/Fixtures/StatusScreens.cs by Tools/sync-flavours.sh.
// Edit that file and rerun the script instead of this one.

using System.Collections.Generic;
using System.Linq;
using Rayleigh.Sklo.Async.Awaitables;
using Rayleigh.Sklo.Screens;

namespace Rayleigh.Sklo.Tests.Async.Awaitables
{
    public static class StatusLog
    {
        public static readonly List<ScreenStatusChange> Changes = new();

        /// <summary>
        /// Invoked by <see cref="StatusScreen"/> after the change is recorded. Throw from it to test a throwing
        /// handler.
        /// </summary>
        public static System.Action<ScreenStatusChange> Handler;

        /// <summary>
        /// Changes as strings, such as "StatusScreenA:Created>Showing".
        /// </summary>
        public static string[] Names =>
            Changes.Select(change => $"{change.Screen.GetType().Name}:{change.Previous}>{change.Current}").ToArray();

        public static void Reset()
        {
            Changes.Clear();
            Handler = null;
        }
    }

    /// <summary>
    /// Records its status changes in <see cref="StatusLog"/>, and its callbacks in <see cref="Calls"/>.
    /// </summary>
    public abstract class StatusScreen : TestScreen
    {
        protected override void OnCompose(ScreenCompositor<AsyncScreenLayer> compositor) =>
            compositor.AddLayer<LayerN>();

        protected override void OnStatusChanged(ScreenStatusChange change)
        {
            StatusLog.Changes.Add(change);
            StatusLog.Handler?.Invoke(change);
        }
    }

    public sealed class StatusScreenA : StatusScreen
    {
    }

    public sealed class StatusScreenB : StatusScreen
    {
    }

    public sealed class StatusScreenC : StatusScreen
    {
    }
}
