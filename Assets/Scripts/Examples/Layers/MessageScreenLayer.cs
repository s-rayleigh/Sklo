using Rayleigh.Sklo.Layers;
using Sklo.Examples.Data;
using Sklo.Examples.Layers.Views;

namespace Sklo.Examples.Layers
{
    public sealed class MessageScreenLayer : ScreenLayer<MessageScreenLayer, MessageLayerView>,
        ILayerWithArgs<MessageData>
    {
        public void ApplyArgs(MessageData args) => View.SetMessage(args);
        
        public void Close() => Screen.Hide();
    }
}