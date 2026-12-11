// Generated from Tests/Runtime/Async/Tasks/Fixtures/Screens.cs by Tools/sync-flavours.sh.
// Edit that file and rerun the script instead of this one.

using System;
using System.Threading;
using Rayleigh.Sklo.Async.Awaitables;
using UnityEngine;

namespace Rayleigh.Sklo.Tests.Async.Awaitables
{
    /// <summary>
    /// Records its callbacks in <see cref="Calls"/> and can be held by <see cref="Gates"/>.
    /// </summary>
    public abstract class TestScreen : AsyncScreen
    {
        protected override Awaitable OnShow(CancellationToken cancellationToken) =>
            Calls.Run(this, "Show", null, cancellationToken);

        protected override Awaitable OnHide(CancellationToken cancellationToken) =>
            Calls.Run(this, "Hide", null, cancellationToken);
    }

    // LayerA and LayerB are transitional, LayerN is not.

    public sealed class ScreenA : TestScreen
    {
        protected override void OnCompose(ScreenCompositor<AsyncScreenLayer> compositor)
        {
            compositor.AddLayer<LayerA>();
            compositor.AddLayer<LayerN>();
        }
    }

    public sealed class ScreenB : TestScreen
    {
        protected override void OnCompose(ScreenCompositor<AsyncScreenLayer> compositor)
        {
            compositor.AddLayer<LayerA>();
            compositor.AddLayer<LayerB>();
        }
    }

    public sealed class ScreenC : TestScreen
    {
        protected override void OnCompose(ScreenCompositor<AsyncScreenLayer> compositor) =>
            compositor.AddLayer<LayerB>();
    }

    /// <summary>
    /// Passes its arguments to a transitional and a non-transitional layer.
    /// </summary>
    public sealed class ArgScreen : AsyncScreen<string>
    {
        public string Value => Args;

        protected override void OnCompose(ScreenCompositor<AsyncScreenLayer> compositor, string args)
        {
            compositor.AddLayer<ArgLayer, string>(args);
            compositor.AddLayer<ArgLayerN, string>(args);
        }

        protected override Awaitable OnShow(CancellationToken cancellationToken) =>
            Calls.Run(this, "Show", Args, cancellationToken);

        protected override Awaitable OnHide(CancellationToken cancellationToken) =>
            Calls.Run(this, "Hide", Args, cancellationToken);
    }

    public abstract class PriorityScreen : TestScreen
    {
        public abstract int Priority { get; }

        protected override void OnCompose(ScreenCompositor<AsyncScreenLayer> compositor) =>
            compositor.AddLayer<LayerN>();
    }

    public sealed class P1 : PriorityScreen
    {
        public override int Priority => 1;
    }

    public sealed class P2 : PriorityScreen
    {
        public override int Priority => 2;
    }

    public sealed class P3 : PriorityScreen
    {
        public override int Priority => 3;
    }

    /// <summary>
    /// Fails to compose after adding a layer.
    /// </summary>
    public sealed class FailingScreen : TestScreen
    {
        protected override void OnCompose(ScreenCompositor<AsyncScreenLayer> compositor)
        {
            compositor.AddLayer<LayerN>();
            throw new InvalidOperationException("compose failed");
        }
    }

    /// <summary>
    /// Its OnShow throws after it is released.
    /// </summary>
    public sealed class ThrowingScreen : TestScreen
    {
        protected override void OnCompose(ScreenCompositor<AsyncScreenLayer> compositor) =>
            compositor.AddLayer<LayerN>();

        protected override async Awaitable OnShow(CancellationToken cancellationToken)
        {
            await base.OnShow(cancellationToken);
            throw new InvalidOperationException("show failed");
        }
    }

    /// <summary>
    /// Its OnShow throws before returning, without starting an asynchronous callback.
    /// </summary>
    public sealed class EagerThrowingScreen : TestScreen
    {
        protected override void OnCompose(ScreenCompositor<AsyncScreenLayer> compositor) =>
            compositor.AddLayer<LayerN>();

        protected override Awaitable OnShow(CancellationToken cancellationToken) =>
            throw new InvalidOperationException("eager show failed");
    }
}
