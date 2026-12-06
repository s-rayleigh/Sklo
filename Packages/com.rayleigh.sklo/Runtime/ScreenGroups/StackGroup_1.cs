using System;
using System.Diagnostics.CodeAnalysis;
using Rayleigh.Sklo.LayerViews.Providers;
using Rayleigh.Sklo.ScreenGroups.Cores;
using Rayleigh.Sklo.ScreenManagers;
using Rayleigh.Sklo.Screens;

namespace Rayleigh.Sklo.ScreenGroups
{
    /// <summary>
    /// Any number of screens. Every pushed screen stays displayed, the top one is in front and only it can be
    /// hidden. Each screen has its own container. Typically used for modals and dialogs.
    /// </summary>
    public sealed class StackGroup<TScreen> : ScreenGroup<TScreen>, IStackGroup where TScreen : Screen
    {
        private new StackCore Core => (StackCore)base.Core;

        internal StackGroup(BaseScreenManager manager, ILayerViewProvider layerViewProvider)
            : base(manager, layerViewProvider, GroupContainerNames.Stack, group => new StackCore(group))
        {
        }

        [MaybeNull]
        public TScreen Top => (TScreen)Core.Top;

        BaseScreen IStackGroup.Top => Core.Top;

        /// <summary>
        /// Displays the screen on top. Screens below stay displayed and do not receive any callbacks.
        /// </summary>
        public T Push<T>() where T : TScreen, new() => PushScreen(new T());

        /// <inheritdoc cref="Push{T}"/>
        public T Push<T, TArgs>(TArgs args) where T : TScreen, IScreenWithArgs<TArgs>, new() =>
            PushScreen(ScreenArgs.Create<T, TArgs>(args));

        /// <summary>
        /// Hides the top screen.
        /// </summary>
        /// <exception cref="InvalidOperationException">The stack is empty.</exception>
        public void Pop() => Run(Core.BeginPop());

        /// <summary>
        /// Hides the top screen and shows a new one in a single operation. The new screen reuses the container of
        /// the old one, and transitional layers move to it.
        /// </summary>
        /// <exception cref="InvalidOperationException">The stack is empty.</exception>
        public T Replace<T>() where T : TScreen, new() => ReplaceScreen(new T());

        /// <inheritdoc cref="Replace{T}"/>
        public T Replace<T, TArgs>(TArgs args) where T : TScreen, IScreenWithArgs<TArgs>, new() =>
            ReplaceScreen(ScreenArgs.Create<T, TArgs>(args));

        /// <summary>
        /// Hides all screens, from the top down.
        /// </summary>
        public void HideAll()
        {
            var operation = Core.BeginHideAll(forDestroy: false);
            if (operation is not null)
                Run(operation);
        }

        private T PushScreen<T>(T screen) where T : TScreen
        {
            Run(Core.BeginPush(screen));
            return screen;
        }

        private T ReplaceScreen<T>(T screen) where T : TScreen
        {
            Run(Core.BeginReplace(screen));
            return screen;
        }

        internal override void ShowQueued(TScreen screen) => PushScreen(screen);

        internal override void HideScreen(TScreen screen)
        {
            if (Core.Top != screen)
                throw new InvalidOperationException("Only the top screen of a stack can be hidden.");
            Pop();
        }
    }
}
