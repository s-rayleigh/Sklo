using Rayleigh.Sklo.Layers;
using Sklo.Examples.Layers.Views;
using UnityEngine;

namespace Sklo.Examples.Layers
{
    public sealed class SettingsLayer : ScreenLayer<SettingsLayer, SettingsLayerView>, IScreenGroupsHolderLayer
    {
        public ExampleGroups Groups { get; set; }

        public void ToggleBack()
        {
            var result = Groups.Main.Back();
            if (result is null)
                Debug.Log("cannot return back, the history is empty");
        }
    }
}