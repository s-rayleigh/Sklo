using Rayleigh.Sklo.Layers;
using Sklo.Examples.Layers.Views;
using Sklo.Examples.Screens;

namespace Sklo.Examples.Layers
{
    public sealed class MainScreenLayer : ScreenLayer<MainScreenLayer, MainScreenLayerView>, IScreenGroupsHolderLayer 
    {
        public ExampleGroups Groups { get; set; }

        public void OpenSettingsScreen() => Groups.Main.SwitchTo<SettingsScreen>();
        public void OpenPopupMessagesScreen() => Groups.Main.SwitchTo<PopupMessagesScreen>();
        public void ShowQuitConfirmationScreen() => Groups.Modals.Push<QuitConfirmationScreen>();
    }
}