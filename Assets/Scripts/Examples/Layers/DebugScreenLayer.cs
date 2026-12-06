using Rayleigh.Sklo.ScreenGroups;
using Rayleigh.Sklo.Layers;
using Rayleigh.Sklo.Screens;
using Sklo.Examples.Layers.Views;

namespace Sklo.Examples.Layers
{
    public sealed class DebugScreenLayer : ScreenLayer<DebugScreenLayer, DebugScreenLayerView>,
        IScreenGroupsHolderLayer
    {
        public ExampleGroups Groups { get; set; }

        protected override void OnShow()
        {
            base.OnShow();
            Groups.Manager.AfterScreenShow += OnScreenShow;
            Groups.Manager.AfterScreenHide += OnScreenHide;
            View.UpdateList(Groups.Manager.DisplayedScreens);
        }

        protected override void OnHide()
        {
            Groups.Manager.AfterScreenShow -= OnScreenShow;
            Groups.Manager.AfterScreenHide -= OnScreenHide;
            base.OnHide();
        }

        private void OnScreenShow(BaseScreen screen, IScreenGroup group) =>
            View.UpdateList(Groups.Manager.DisplayedScreens);

        private void OnScreenHide(BaseScreen screen, IScreenGroup group) =>
            View.UpdateList(Groups.Manager.DisplayedScreens);

        public void ToggleDebugInfo() => View.ToggleContent();
    }
}