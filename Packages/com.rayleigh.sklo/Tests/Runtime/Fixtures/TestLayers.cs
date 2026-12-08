using System.Collections.Generic;
using Rayleigh.Sklo.Layers;
using Rayleigh.Sklo.LayerViews;

namespace Rayleigh.Sklo.Tests
{
    public static class Log
    {
        public static readonly List<string> Entries = new();
    }

    public abstract class LoggingLayer<TLayer, TView> : ScreenLayer<TLayer, TView>
        where TLayer : LoggingLayer<TLayer, TView>, new()
        where TView : ScreenLayerView<TView, TLayer>
    {
        protected override void OnShow() => Log.Entries.Add($"{GetType().Name}.Show");
        protected override void OnHide() => Log.Entries.Add($"{GetType().Name}.Hide");
        protected override void OnTransition() => Log.Entries.Add($"{GetType().Name}.Transition");
    }

    public sealed class LayerA : LoggingLayer<LayerA, ViewA> { }
    public sealed class LayerB : LoggingLayer<LayerB, ViewB> { }

    public sealed class LayerN : LoggingLayer<LayerN, ViewN>
    {
        public override bool Transitional => false;
    }
}
