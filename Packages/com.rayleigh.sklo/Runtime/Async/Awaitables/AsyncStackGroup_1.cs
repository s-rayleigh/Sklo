// Generated from Runtime/Async/Tasks/AsyncStackGroup_1.cs by Tools/sync-flavours.sh.
// Edit that file and rerun the script instead of this one.

using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using Rayleigh.Sklo.LayerViews.Providers;
using Rayleigh.Sklo.ScreenGroups;
using Rayleigh.Sklo.ScreenGroups.Cores;
using Rayleigh.Sklo.ScreenManagers;
using Rayleigh.Sklo.Screens;
using UnityEngine;

namespace Rayleigh.Sklo.Async.Awaitables
{
    /// <summary>
    /// Any number of screens. Every pushed screen stays displayed, the top one is in front and only it can be
    /// hidden. Each screen has its own container. Typically used for modals and dialogs.
    /// </summary>
    /// <remarks>
    /// A returned task finishes when the operation is complete. Cancellation makes the callbacks of screens and
    /// layers finish immediately, but the operation still happens.
    /// </remarks>
    public sealed class AsyncStackGroup<TScreen> : AsyncScreenGroup<TScreen, Awaitable>, IStackGroup, IAsyncScreenGroup
        where TScreen : AsyncScreen
    {
        private new StackCore Core => (StackCore)base.Core;

        internal AsyncStackGroup(BaseScreenManager manager, ILayerViewProvider layerViewProvider)
            : base(manager, layerViewProvider, GroupContainerNames.Stack, group => new StackCore(group))
        {
        }

        [MaybeNull]
        public TScreen Top => (TScreen)Core.Top;

        BaseScreen IStackGroup.Top => Core.Top;

        /// <summary>
        /// Displays the screen on top. Screens below stay displayed and do not receive any callbacks.
        /// </summary>
        public Awaitable<T> Push<T>(CancellationToken cancellationToken = default) where T : TScreen, new() =>
            PushScreen(new T(), cancellationToken);

        /// <inheritdoc cref="Push{T}"/>
        public Awaitable<T> Push<T, TArgs>(TArgs args, CancellationToken cancellationToken = default)
            where T : TScreen, IScreenWithArgs<TArgs>, new() =>
            PushScreen(ScreenArgs.Create<T, TArgs>(args), cancellationToken);

        /// <summary>
        /// Hides the top screen.
        /// </summary>
        /// <exception cref="InvalidOperationException">The stack is empty.</exception>
        public async Awaitable Pop(CancellationToken cancellationToken = default) =>
            await AsyncGroupOperations.Run(this, Core.BeginPop(), cancellationToken);

        /// <summary>
        /// Hides the top screen and shows a new one in a single operation. The new screen reuses the container of
        /// the old one, and transitional layers move to it.
        /// </summary>
        /// <exception cref="InvalidOperationException">The stack is empty.</exception>
        public Awaitable<T> Replace<T>(CancellationToken cancellationToken = default) where T : TScreen, new() =>
            ReplaceScreen(new T(), cancellationToken);

        /// <inheritdoc cref="Replace{T}"/>
        public Awaitable<T> Replace<T, TArgs>(TArgs args, CancellationToken cancellationToken = default)
            where T : TScreen, IScreenWithArgs<TArgs>, new() =>
            ReplaceScreen(ScreenArgs.Create<T, TArgs>(args), cancellationToken);

        /// <summary>
        /// Hides all screens, from the top down.
        /// </summary>
        public async Awaitable HideAll(CancellationToken cancellationToken = default)
        {
            var operation = Core.BeginHideAll(forDestroy: false);
            if (operation is not null)
                await AsyncGroupOperations.Run(this, operation, cancellationToken);
        }

        public override Awaitable DestroyAsync(CancellationToken cancellationToken = default) =>
            AsyncGroupOperations.Destroy(this, cancellationToken);

        private async Awaitable<T> PushScreen<T>(T screen, CancellationToken cancellationToken) where T : TScreen
        {
            await AsyncGroupOperations.Run(this, Core.BeginPush(screen), cancellationToken);
            return screen;
        }

        private async Awaitable<T> ReplaceScreen<T>(T screen, CancellationToken cancellationToken) where T : TScreen
        {
            await AsyncGroupOperations.Run(this, Core.BeginReplace(screen), cancellationToken);
            return screen;
        }

        internal override void ShowQueued(TScreen screen, Action<TScreen, Exception> showFailed) =>
            AsyncGroupOperations.ShowQueued(PushScreen(screen, CancellationToken.None), screen, showFailed).Forget();

        internal override void DestroyOnDispose()
        {
            if (IsActive)
                DestroyAsync(new CancellationToken(true)).Forget();
        }

        Awaitable IAsyncScreenGroup.HideScreen(AsyncScreen screen, CancellationToken cancellationToken)
        {
            if (Core.Top != screen)
                throw new InvalidOperationException("Only the top screen of a stack can be hidden.");
            return Pop(cancellationToken);
        }
    }
}
