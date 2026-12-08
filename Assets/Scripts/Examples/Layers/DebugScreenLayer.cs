using Rayleigh.Sklo.ScreenGroups;
using Rayleigh.Sklo.Layers;
using Rayleigh.Sklo.Screens;
using Sklo.Examples.Layers.Views;
using VContainer;

namespace Sklo.Examples.Layers
{
    public sealed class DebugScreenLayer : ScreenLayer<DebugScreenLayer, DebugScreenLayerView>
    {
        [Inject]
        private ExampleGroups _groups;

        protected override void OnShow()
        {
            base.OnShow();
            _groups.Manager.AfterScreenShow += OnScreenShow;
            _groups.Manager.AfterScreenHide += OnScreenHide;
            View.UpdateList(_groups.Manager.DisplayedScreens);
        }

        protected override void OnHide()
        {
            _groups.Manager.AfterScreenShow -= OnScreenShow;
            _groups.Manager.AfterScreenHide -= OnScreenHide;
            base.OnHide();
        }

        private void OnScreenShow(BaseScreen screen, IScreenGroup group) =>
            View.UpdateList(_groups.Manager.DisplayedScreens);

        private void OnScreenHide(BaseScreen screen, IScreenGroup group) =>
            View.UpdateList(_groups.Manager.DisplayedScreens);

        public void ToggleDebugInfo() => View.ToggleContent();
    }
}