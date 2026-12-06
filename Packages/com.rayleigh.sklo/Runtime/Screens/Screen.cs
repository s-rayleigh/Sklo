using System;
using Rayleigh.Sklo.Layers;
using Rayleigh.Sklo.ScreenGroups;

namespace Rayleigh.Sklo.Screens
{
    public abstract class Screen : BaseScreen<ScreenLayer>
    {
        /// <summary>
        /// Hides the screen from its group: in a slot it hides the current screen, in a stack it pops,
        /// in a set it hides this screen.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// The screen is not displayed, or it is in a stack and it is not the top screen.
        /// </exception>
        public void Hide()
        {
            if (GroupInternal is not ISyncScreenGroup group)
                throw new InvalidOperationException("The screen is not displayed in a group.");
            group.HideScreen(this);
        }

        internal void NotifyShown()
        {
            Displayed = true;
            OnShow();
        }

        protected virtual void OnShow()
        {
        }

        internal void NotifyHidden()
        {
            Displayed = false;
            OnHide();
        }

        protected virtual void OnHide()
        {
        }
    }
}
