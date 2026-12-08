using Rayleigh.Sklo.Screens;

namespace Rayleigh.Sklo.Layers
{
    public abstract class ScreenLayer : BaseScreenLayer
    {
        /// <inheritdoc cref="BaseScreenLayer.Screen"/>
        public new Screen Screen => (Screen)base.Screen;

        internal void NotifyShown() => OnShow();

        protected virtual void OnShow()
        {
        }

        internal void NotifyTransition() => OnTransition();

        protected virtual void OnTransition()
        {
        }
        
        internal void NotifyHidden() => OnHide();

        protected virtual void OnHide()
        {
        }
    }
}