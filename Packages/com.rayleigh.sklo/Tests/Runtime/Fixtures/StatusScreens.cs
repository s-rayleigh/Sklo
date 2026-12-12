using System;
using System.Collections.Generic;
using System.Linq;
using Rayleigh.Sklo.Layers;
using Rayleigh.Sklo.Screens;

namespace Rayleigh.Sklo.Tests
{
    /// <summary>
    /// A status change received by a screen, with the value of <see cref="BaseScreen.Status"/> at the time of the
    /// call.
    /// </summary>
    public readonly struct StatusEntry
    {
        public readonly ScreenStatusChange Change;
        public readonly ScreenStatus StatusAtCall;
        public readonly bool IsActiveAtCall;

        /// <summary>
        /// "callback" for <c>OnStatusChanged</c> or "event" for <c>StatusChanged</c>.
        /// </summary>
        public readonly string Source;

        public StatusEntry(ScreenStatusChange change, ScreenStatus statusAtCall, bool isActiveAtCall, string source)
        {
            Change = change;
            StatusAtCall = statusAtCall;
            IsActiveAtCall = isActiveAtCall;
            Source = source;
        }

        /// <summary>
        /// Such as "StatusA:Created>Showing".
        /// </summary>
        public override string ToString() =>
            $"{Change.Screen.GetType().Name}:{Change.Previous}>{Change.Current}";
    }

    public static class StatusLog
    {
        public static readonly List<StatusEntry> Entries = new();

        /// <summary>
        /// Invoked by <see cref="StatusScreen.OnStatusChanged"/> after the change is recorded. Throw from it to test
        /// a throwing handler.
        /// </summary>
        public static Action<ScreenStatusChange> Handler;

        /// <summary>
        /// Changes received by <c>OnStatusChanged</c>, such as "StatusA:Created>Showing".
        /// </summary>
        public static string[] Callbacks =>
            Entries.Where(entry => entry.Source == "callback").Select(entry => entry.ToString()).ToArray();

        public static void Reset()
        {
            Entries.Clear();
            Handler = null;
        }

        /// <summary>
        /// Records the changes the screen's <see cref="BaseScreen.StatusChanged"/> event receives.
        /// </summary>
        public static void Subscribe(BaseScreen screen) => screen.StatusChanged += change =>
            Entries.Add(new StatusEntry(change, change.Screen.Status, change.Screen.IsActive, "event"));
    }

    /// <summary>
    /// Records its status changes in <see cref="StatusLog"/> and logs its callbacks with their status, such as
    /// "StatusA.Show:Showing". The callbacks throw for the entries in <see cref="Log.Faults"/>, such as
    /// "StatusA.Show".
    /// </summary>
    public abstract class StatusScreen : Screen
    {
        protected override void OnCompose(ScreenCompositor<ScreenLayer> compositor) => compositor.AddLayer<LayerN>();

        protected override void OnStatusChanged(ScreenStatusChange change)
        {
            StatusLog.Entries.Add(new StatusEntry(change, Status, IsActive, "callback"));
            StatusLog.Handler?.Invoke(change);
        }

        protected override void OnShow()
        {
            Log.Entries.Add($"{GetType().Name}.Show:{Status}");
            Log.Add($"{GetType().Name}.Show");
        }

        protected override void OnHide()
        {
            Log.Entries.Add($"{GetType().Name}.Hide:{Status}");
            Log.Add($"{GetType().Name}.Hide");
        }
    }

    public sealed class StatusA : StatusScreen { }
    public sealed class StatusB : StatusScreen { }
    public sealed class StatusC : StatusScreen { }

    /// <summary>
    /// Fails to compose after adding a layer, before its status becomes <see cref="ScreenStatus.Showing"/>.
    /// </summary>
    public sealed class FailingStatusScreen : StatusScreen
    {
        protected override void OnCompose(ScreenCompositor<ScreenLayer> compositor)
        {
            compositor.AddLayer<LayerN>();
            throw new InvalidOperationException("compose failed");
        }
    }
}
