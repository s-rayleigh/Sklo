using Rayleigh.Sklo.Layers;
using Sklo.Examples.Data;
using Sklo.Examples.Layers.Views;
using Sklo.Examples.Screens;
using UnityEngine;

namespace Sklo.Examples.Layers
{
    public sealed class PopupMessagesLayer : ScreenLayer<PopupMessagesLayer, PopupMessagesLayerView>,
        IScreenGroupsHolderLayer
    {
        public ExampleGroups Groups { get; set; }

        public void ShowMessage(MessageData data)
        {
            if (string.IsNullOrWhiteSpace(data.Text))
            {
                Debug.Log("Cannot show an empty message.", View);
                return;
            }

            Groups.Modals.Push<MessageScreen, MessageData>(data);
        }

        public void ToggleBack() => Groups.Main.Back();
    }
}
