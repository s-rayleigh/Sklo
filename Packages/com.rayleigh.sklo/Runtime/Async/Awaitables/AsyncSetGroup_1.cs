// Generated from Runtime/Async/Tasks/AsyncSetGroup_1.cs by Tools/sync-flavours.sh.
// Edit that file and rerun the script instead of this one.

using System;
using System.Collections.Generic;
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
    /// Any number of independent screens. Each screen has its own container, ordered by the comparer given when
    /// the group is created. Screens that compare equal, or all screens without a comparer, keep insertion order.
    /// Operations can run concurrently. Typically used for overlays, HUD and toasts.
    /// </summary>
    /// <remarks>
    /// A returned task finishes when the operation is complete. Cancellation makes the callbacks of screens and
    /// layers finish immediately, but the operation still happens.
    /// </remarks>
    public sealed class AsyncSetGroup<TScreen> : AsyncScreenGroup<TScreen, Awaitable>, ISetGroup, IAsyncScreenGroup
        where TScreen : AsyncScreen
    {
        private new SetCore Core => (SetCore)base.Core;

        internal AsyncSetGroup(BaseScreenManager manager, IComparer<TScreen> comparer,
            ILayerViewProvider layerViewProvider)
            : base(manager, layerViewProvider, GroupContainerNames.Set,
                group => new SetCore(group, SetCore.ToComparison(comparer)))
        {
        }

        public Awaitable<T> Show<T>(CancellationToken cancellationToken = default) where T : TScreen, new() =>
            ShowScreen(new T(), cancellationToken);

        public Awaitable<T> Show<T, TArgs>(TArgs args, CancellationToken cancellationToken = default)
            where T : TScreen, IScreenWithArgs<TArgs>, new() =>
            ShowScreen(ScreenArgs.Create<T, TArgs>(args), cancellationToken);

        /// <exception cref="InvalidOperationException">The screen is not displayed in this group.</exception>
        public async Awaitable Hide(TScreen screen, CancellationToken cancellationToken = default) =>
            await AsyncGroupOperations.Run(this, Core.BeginHide(screen), cancellationToken);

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

        private async Awaitable<T> ShowScreen<T>(T screen, CancellationToken cancellationToken) where T : TScreen
        {
            await AsyncGroupOperations.Run(this, Core.BeginShow(screen), cancellationToken);
            return screen;
        }

        internal override void ShowQueued(TScreen screen, Action<TScreen, Exception> showFailed) =>
            AsyncGroupOperations.ShowQueued(ShowScreen(screen, CancellationToken.None), screen, showFailed).Forget();

        internal override void DestroyOnDispose()
        {
            if (IsActive)
                DestroyAsync(new CancellationToken(true)).Forget();
        }

        Awaitable IAsyncScreenGroup.HideScreen(AsyncScreen screen, CancellationToken cancellationToken) =>
            Hide((TScreen)screen, cancellationToken);
    }
}
