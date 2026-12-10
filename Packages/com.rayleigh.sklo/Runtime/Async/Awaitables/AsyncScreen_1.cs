// Generated from Runtime/Async/Tasks/AsyncScreen_1.cs by Tools/sync-flavours.sh.
// Edit that file and rerun the script instead of this one.

using System.Collections.Generic;
using Rayleigh.Sklo.Screens;

namespace Rayleigh.Sklo.Async.Awaitables
{
    /// <summary>
    /// An async screen that is shown with arguments of type <typeparamref name="TArgs"/>.
    /// </summary>
    /// <remarks>
    /// Show it with group overloads that accept arguments. The screen keeps its arguments,
    /// so it is composed with the same arguments when it is shown again from the history.
    /// Two screens of the same type are the same if their arguments are equal, see <see cref="BaseScreen.SameAs"/>.
    /// </remarks>
    /// <typeparam name="TArgs">Type of the arguments the screen expects.</typeparam>
    public abstract class AsyncScreen<TArgs> : AsyncScreen, IScreenWithArgs<TArgs>, IScreenArgsReceiver<TArgs>
    {
        private bool _hasArgs;

        /// <summary>
        /// Arguments the screen was shown with.
        /// </summary>
        protected TArgs Args { get; private set; }

        bool IScreenArgsReceiver.HasArgs => _hasArgs;

        bool IScreenArgsReceiver.ArgsEqual(IScreenArgsReceiver other) =>
            other is AsyncScreen<TArgs> screen && EqualityComparer<TArgs>.Default.Equals(Args, screen.Args);

        void IScreenArgsReceiver<TArgs>.SetArgs(TArgs args)
        {
            Args = args;
            _hasArgs = true;
        }

        protected sealed override void OnCompose(ScreenCompositor<AsyncScreenLayer> compositor) =>
            OnCompose(compositor, Args);

        /// <summary>
        /// Adds layers to the screen.
        /// </summary>
        /// <param name="compositor">Compositor used to add layers.</param>
        /// <param name="args">Arguments the screen was shown with.</param>
        protected abstract void OnCompose(ScreenCompositor<AsyncScreenLayer> compositor, TArgs args);
    }
}
