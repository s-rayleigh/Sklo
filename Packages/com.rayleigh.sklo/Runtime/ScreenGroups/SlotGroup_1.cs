using System;
using System.Diagnostics.CodeAnalysis;
using Rayleigh.Sklo.LayerViews.Providers;
using Rayleigh.Sklo.ScreenGroups.Cores;
using Rayleigh.Sklo.ScreenManagers;
using Rayleigh.Sklo.Screens;

namespace Rayleigh.Sklo.ScreenGroups
{
    /// <summary>
    /// At most one screen, plus history. Showing a screen replaces the current one, and transitional layers move
    /// from the old screen to the new one. Typically used for main screens.
    /// </summary>
    public sealed class SlotGroup<TScreen> : ScreenGroup<TScreen>, ISlotGroup where TScreen : Screen
    {
        private new SlotCore Core => (SlotCore)base.Core;

        internal SlotGroup(BaseScreenManager manager, ILayerViewProvider layerViewProvider)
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
        public T SwitchTo<T>(bool excludeFromHistory = false) where T : TScreen, new() =>
            SwitchToScreen(new T(), excludeFromHistory);

        /// <inheritdoc cref="SwitchTo{T}"/>
        public T SwitchTo<T, TArgs>(TArgs args, bool excludeFromHistory = false)
            where T : TScreen, IScreenWithArgs<TArgs>, new() =>
            SwitchToScreen(ScreenArgs.Create<T, TArgs>(args), excludeFromHistory);

        /// <summary>
        /// Shows the screen at the top of the history, with the arguments it was shown with.
        /// </summary>
        /// <returns>The shown screen, or null if the history is empty.</returns>
        [return: MaybeNull]
        public TScreen Back()
        {
            var operation = Core.BeginBack(out var screen);
            if (operation is null)
                return screen is null ? null : Current;
            Run(operation);
            return (TScreen)screen;
        }

        /// <summary>
        /// Hides the current screen. Does nothing if the slot is empty.
        /// </summary>
        public void Hide()
        {
            var operation = Core.BeginHide();
            if (operation is not null)
                Run(operation);
        }

        private T SwitchToScreen<T>(T screen, bool excludeFromHistory) where T : TScreen
        {
            var operation = Core.BeginShow(screen, excludeFromHistory);
            if (operation is null)
                return (T)Core.Current;
            Run(operation);
            return screen;
        }

        internal override void ShowQueued(TScreen screen) => SwitchToScreen(screen, excludeFromHistory: false);

        internal override void HideScreen(TScreen screen)
        {
            if (Core.Current != screen)
                throw new InvalidOperationException("The screen is not the current screen of the slot.");
            Hide();
        }
    }
}
