using Rayleigh.Sklo.Layers;
using Sklo.Examples.Layers.Views;
using Sklo.Examples.Screens;
using VContainer;

namespace Sklo.Examples.Layers
{
    public sealed class MainScreenLayer : ScreenLayer<MainScreenLayer, MainScreenLayerView>
    {
        [Inject]
        private ExampleGroups _groups;

        public void OpenSettingsScreen() => _groups.Main.SwitchTo<SettingsScreen>();
        public void OpenPopupMessagesScreen() => _groups.Main.SwitchTo<PopupMessagesScreen>();
        public void ShowQuitConfirmationScreen() => _groups.Modals.Push<QuitConfirmationScreen>();
    }
}