using System;
using Rayleigh.Sklo.Screens;

namespace Rayleigh.Sklo.ScreenGroups.Queues
{
    /// <summary>
    /// A group that a <see cref="ScreenQueue{TScreen}"/> shows its screens in.
    /// </summary>
    internal interface IScreenQueueTarget<TScreen> where TScreen : BaseScreen
    {
        /// <summary>
        /// Idle and not blocked.
        /// </summary>
        bool IsReady { get; }

        /// <summary>
        /// Raised when the target becomes ready.
        /// </summary>
        event Action Ready;

        /// <summary>
        /// Starts showing a queued screen. The target must become busy synchronously, before this method returns,
        /// so the other queues of the same target see that it is not ready anymore.
        /// </summary>
        /// <param name="screen">Screen to show.</param>
        /// <param name="showFailed">
        /// Called if the show fails asynchronously. A synchronous failure is thrown from this method instead.
        /// </param>
        void ShowQueued(TScreen screen, Action<TScreen, Exception> showFailed);
    }
}
