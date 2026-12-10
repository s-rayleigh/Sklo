// Generated from Tests/Runtime/Async/Tasks/Fixtures/Layers.cs by Tools/sync-flavours.sh.
// Edit that file and rerun the script instead of this one.

using System.Threading;
using Cysharp.Threading.Tasks;
using Rayleigh.Sklo.Async.UniTasks;
using Rayleigh.Sklo.LayerViews;
using Rayleigh.Sklo.Layers;

namespace Rayleigh.Sklo.Tests.Async.UniTasks
{
    /// <summary>
    /// Records its callbacks in <see cref="Calls"/> and can be held by <see cref="Gates"/>.
    /// </summary>
    public abstract class TestLayer<TLayer, TView> : AsyncScreenLayer<TLayer, TView>
        where TLayer : TestLayer<TLayer, TView>, new()
        where TView : ScreenLayerView<TView, TLayer>
    {
        protected virtual string LoggedArgs => null;

        protected override UniTask OnShow(CancellationToken cancellationToken) =>
            Calls.Run(this, "Show", LoggedArgs, cancellationToken);

        protected override UniTask OnTransition(CancellationToken cancellationToken) =>
            Calls.Run(this, "Transition", LoggedArgs, cancellationToken);

        protected override UniTask OnHide(CancellationToken cancellationToken) =>
            Calls.Run(this, "Hide", LoggedArgs, cancellationToken);
    }

    public sealed class LayerA : TestLayer<LayerA, ViewA> { }

    public sealed class LayerB : TestLayer<LayerB, ViewB> { }

    public sealed class LayerN : TestLayer<LayerN, ViewN>
    {
        public override bool Transitional => false;
    }

    public sealed class ArgLayer : TestLayer<ArgLayer, ArgView>, ILayerWithArgs<string>
    {
        public string Args { get; private set; }

        protected override string LoggedArgs => Args;

        public void ApplyArgs(string args) => Args = args;
    }

    public sealed class ArgLayerN : TestLayer<ArgLayerN, ArgViewN>, ILayerWithArgs<string>
    {
        public string Args { get; private set; }

        public override bool Transitional => false;

        protected override string LoggedArgs => Args;

        public void ApplyArgs(string args) => Args = args;
    }
}
