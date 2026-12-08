using Rayleigh.Sklo.Layers;
using Sklo.Examples.Layers.Views;
using UnityEngine;
using VContainer;

namespace Sklo.Examples.Layers
{
    public sealed class SettingsLayer : ScreenLayer<SettingsLayer, SettingsLayerView>
    {
        [Inject]
        private ExampleGroups _groups;

        public void ToggleBack()
        {
            var result = _groups.Main.Back();
            if (result is null)
                Debug.Log("cannot return back, the history is empty");
        }
    }
}