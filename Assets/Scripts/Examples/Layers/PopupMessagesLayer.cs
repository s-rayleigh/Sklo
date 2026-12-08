using Rayleigh.Sklo.Layers;
using Sklo.Examples.Data;
using Sklo.Examples.Layers.Views;
using Sklo.Examples.Screens;
using UnityEngine;
using VContainer;

namespace Sklo.Examples.Layers
{
    public sealed class PopupMessagesLayer : ScreenLayer<PopupMessagesLayer, PopupMessagesLayerView>
    {
        [Inject]
        private ExampleGroups _groups;

        public void ShowMessage(MessageData data)
        {
            if (string.IsNullOrWhiteSpace(data.Text))
            {
                Debug.Log("Cannot show an empty message.", View);
                return;
            }

            _groups.Modals.Push<MessageScreen, MessageData>(data);
        }

        public void ToggleBack() => _groups.Main.Back();
    }
}
