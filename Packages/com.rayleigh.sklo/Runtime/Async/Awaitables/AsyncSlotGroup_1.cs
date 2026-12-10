// Generated from Runtime/Async/Tasks/AsyncSlotGroup_1.cs by Tools/sync-flavours.sh.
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
    /// At most one screen, plus history. Showing a screen replaces the current one, and transitional layers move
    /// from the old screen to the new one. Typically used for main screens.
    /// </summary>
    /// <remarks>
    /// A returned task finishes when the operation is complete. Cancellation makes the callbacks of screens and
    /// layers finish immediately, but the operation still happens.
    /// </remarks>
    public sealed class AsyncSlotGroup<TScreen> : AsyncScreenGroup<TScreen, Awaitable>, ISlotGroup, IAsyncScreenGroup
        where TScreen : AsyncScreen
    {
        private new SlotCore Core => (SlotCore)base.Core;

        internal AsyncSlotGroup(BaseScreenManager manager, ILayerViewProvider layerViewProvider)
            : base(manager, layerViewProvider, GroupContainerNames.Slot, group => new SlotCore(group))
        {
        }

        [MaybeNull]
        public TScreen Current => (TScreen)Core.Current;

        BaseScreen ISlotGroup.Current => Core.Current;

        public bool CanGoBack => Core.CanGoBack;

        /// <summary>
        /// Shows a screen in place of the current one.
        /// </summary>
        /// <remarks>
        /// <para>Screens are compared with <see cref="BaseScreen.SameAs"/>: by type and arguments.</para>
        /// <list type="number">
        /// <item>If the new screen is the same as the current one, does nothing and returns the current screen.</item>
        /// <item>If the new screen is the same as the top of the history, the history entry is popped and
        /// the current screen is not added to the history.</item>
        /// <item>Otherwise the current screen is added to the history, unless it was shown with
        /// <paramref name="excludeFromHistory"/>.</item>
        /// </list>
        /// </remarks>
        /// <param name="excludeFromHistory">Don't add the screen to the history when it is left.</param>
        /// <param name="cancellationToken">Makes the callbacks finish immediately.</param>
        public Awaitable<T> SwitchTo<T>(bool excludeFromHistory = false, CancellationToken cancellationToken = default)
            where T : TScreen, new() =>
            SwitchToScreen(new T(), excludeFromHistory, cancellationToken);

        /// <inheritdoc cref="SwitchTo{T}"/>
        public Awaitable<T> SwitchTo<T, TArgs>(TArgs args, bool excludeFromHistory = false,
            CancellationToken cancellationToken = default) where T : TScreen, IScreenWithArgs<TArgs>, new() =>
            SwitchToScreen(ScreenArgs.Create<T, TArgs>(args), excludeFromHistory, cancellationToken);

        /// <summary>
        /// Shows the screen at the top of the history, with the arguments it was shown with.
        /// </summary>
        /// <returns>The shown screen, or null if the history is empty.</returns>
        public async Awaitable<TScreen> Back(CancellationToken cancellationToken = default)
        {
            var operation = Core.BeginBack(out var screen);
            if (operation is null)
                return screen is null ? null : Current;
            await AsyncGroupOperations.Run(this, operation, cancellationToken);
            return (TScreen)screen;
        }

        /// <summary>
        /// Hides the current screen. Does nothing if the slot is empty.
        /// </summary>
        public async Awaitable Hide(CancellationToken cancellationToken = default)
        {
            var operation = Core.BeginHide();
            if (operation is not null)
                await AsyncGroupOperations.Run(this, operation, cancellationToken);
        }

        public override Awaitable DestroyAsync(CancellationToken cancellationToken = default) =>
            AsyncGroupOperations.Destroy(this, cancellationToken);

        private async Awaitable<T> SwitchToScreen<T>(T screen, bool excludeFromHistory,
            CancellationToken cancellationToken) where T : TScreen
        {
            var operation = Core.BeginShow(screen, excludeFromHistory);
            if (operation is null)
                return (T)Core.Current;
            await AsyncGroupOperations.Run(this, operation, cancellationToken);
            return screen;
        }

        internal override void ShowQueued(TScreen screen, Action<TScreen, Exception> showFailed) =>
            AsyncGroupOperations.ShowQueued(SwitchToScreen(screen, false, CancellationToken.None), screen, showFailed)
                .Forget();

        internal override void DestroyOnDispose()
        {
            if (IsActive)
                DestroyAsync(new CancellationToken(true)).Forget();
        }

        Awaitable IAsyncScreenGroup.HideScreen(AsyncScreen screen, CancellationToken cancellationToken)
        {
            if (Core.Current != screen)
                throw new InvalidOperationException("The screen is not the current screen of the slot.");
            return Hide(cancellationToken);
        }
    }
}
