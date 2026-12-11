using System;
using System.Collections.Generic;
using Rayleigh.Sklo.Layers;
using Rayleigh.Sklo.LayerViews;

namespace Rayleigh.Sklo.Tests
{
    public static class Log
    {
        public static readonly List<string> Entries = new();

        /// <summary>
        /// Adds the entry, such as "LayerA.Show", and throws if it is in <see cref="Faults"/>.
        /// </summary>
        public static void Add(string entry)
        {
            Entries.Add(entry);
            if (Faults.Contains(entry))
                throw new InvalidOperationException($"{entry} failed.");
        }

        /// <summary>
        /// Callbacks that throw <see cref="InvalidOperationException"/> with the message "{entry} failed.",
        /// such as "LayerA.Show failed.", after they are logged.
        /// </summary>
        public static readonly HashSet<string> Faults = new();
    }

    public abstract class LoggingLayer<TLayer, TView> : ScreenLayer<TLayer, TView>
        where TLayer : LoggingLayer<TLayer, TView>, new()
        where TView : ScreenLayerView<TView, TLayer>
    {
        protected override void OnShow() => Log.Add($"{GetType().Name}.Show");
        protected override void OnHide() => Log.Add($"{GetType().Name}.Hide");
        protected override void OnTransition() => Log.Add($"{GetType().Name}.Transition");
    }

    public sealed class LayerA : LoggingLayer<LayerA, ViewA> { }
    public sealed class LayerB : LoggingLayer<LayerB, ViewB> { }

    public sealed class LayerN : LoggingLayer<LayerN, ViewN>
    {
        public override bool Transitional => false;
    }
}
