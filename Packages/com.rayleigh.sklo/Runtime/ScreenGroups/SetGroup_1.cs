using System;
using System.Collections.Generic;
using Rayleigh.Sklo.LayerViews.Providers;
using Rayleigh.Sklo.ScreenGroups.Cores;
using Rayleigh.Sklo.ScreenManagers;
using Rayleigh.Sklo.Screens;

namespace Rayleigh.Sklo.ScreenGroups
{
    /// <summary>
    /// Any number of independent screens. Each screen has its own container, ordered by the comparer given when
    /// the group is created. Screens that compare equal, or all screens without a comparer, keep insertion order.
    /// Operations can run concurrently. Typically used for overlays, HUD and toasts.
    /// </summary>
    public sealed class SetGroup<TScreen> : ScreenGroup<TScreen>, ISetGroup where TScreen : Screen
    {
        private new SetCore Core => (SetCore)base.Core;

        internal SetGroup(BaseScreenManager manager, IComparer<TScreen> comparer,
            ILayerViewProvider layerViewProvider)
            : base(manager, layerViewProvider, GroupContainerNames.Set,
                group => new SetCore(group, SetCore.ToComparison(comparer)))
        {
        }

        public T Show<T>() where T : TScreen, new() => ShowScreen(new T());

        public T Show<T, TArgs>(TArgs args) where T : TScreen, IScreenWithArgs<TArgs>, new() =>
            ShowScreen(ScreenArgs.Create<T, TArgs>(args));

        /// <exception cref="InvalidOperationException">The screen is not displayed in this group.</exception>
        public void Hide(TScreen screen) => Run(Core.BeginHide(screen));

        /// <summary>
        /// Hides all screens, from the top down.
        /// </summary>
        public void HideAll()
        {
            var operation = Core.BeginHideAll(forDestroy: false);
            if (operation is not null)
                Run(operation);
        }

        private T ShowScreen<T>(T screen) where T : TScreen
        {
            Run(Core.BeginShow(screen));
            return screen;
        }

        internal override void ShowQueued(TScreen screen) => ShowScreen(screen);

        internal override void HideScreen(TScreen screen) => Hide(screen);
    }
}
