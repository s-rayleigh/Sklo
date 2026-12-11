using System;
using Rayleigh.Sklo.Layers;
using Rayleigh.Sklo.Screens;

namespace Rayleigh.Sklo.Tests
{
    public class ScreenAB : Screen
    {
        protected override void OnCompose(ScreenCompositor<ScreenLayer> compositor)
        {
            compositor.AddLayer<LayerA>();
            compositor.AddLayer<LayerB>();
        }
    }

    // Same layers in reverse order.
    public class ScreenBA : Screen
    {
        protected override void OnCompose(ScreenCompositor<ScreenLayer> compositor)
        {
            compositor.AddLayer<LayerB>();
            compositor.AddLayer<LayerA>();
        }
    }

    public class ScreenAN : Screen
    {
        protected override void OnCompose(ScreenCompositor<ScreenLayer> compositor)
        {
            compositor.AddLayer<LayerA>();
            compositor.AddLayer<LayerN>();
        }
    }

    public class ScreenN : Screen
    {
        protected override void OnCompose(ScreenCompositor<ScreenLayer> compositor) => compositor.AddLayer<LayerN>();
    }

    public class OtherN : Screen
    {
        protected override void OnCompose(ScreenCompositor<ScreenLayer> compositor) => compositor.AddLayer<LayerN>();
    }

    public sealed class ArgScreen : Screen<int>
    {
        protected override void OnCompose(ScreenCompositor<ScreenLayer> compositor, int args) =>
            compositor.AddLayer<LayerN>();
    }

    public sealed class DuplicateLayerScreen : Screen
    {
        protected override void OnCompose(ScreenCompositor<ScreenLayer> compositor)
        {
            compositor.AddLayer<LayerA>();
            compositor.AddLayer<LayerA>("other");
        }
    }

    public sealed class LookupScreen : Screen
    {
        public LayerA A => GetLayer<LayerA>();
        public LayerB B => GetLayer<LayerB>();
        public bool HasB => TryGetLayer<LayerB>(out _);

        protected override void OnCompose(ScreenCompositor<ScreenLayer> compositor) => compositor.AddLayer<LayerA>();
    }

    /// <summary>
    /// Logs its callbacks like the test layers, so they can fail through <see cref="Log.Faults"/>.
    /// </summary>
    public sealed class LoggingScreen : Screen
    {
        public LayerN N => GetLayer<LayerN>();

        protected override void OnCompose(ScreenCompositor<ScreenLayer> compositor)
        {
            compositor.AddLayer<LayerA>();
            compositor.AddLayer<LayerN>();
        }

        protected override void OnShow() => Log.Add("LoggingScreen.Show");
        protected override void OnHide() => Log.Add("LoggingScreen.Hide");
    }

    public sealed class FailingScreen : Screen
    {
        protected override void OnCompose(ScreenCompositor<ScreenLayer> compositor)
        {
            compositor.AddLayer<LayerN>();
            throw new InvalidOperationException("compose failed");
        }
    }

    public abstract class PriorityScreen : Screen
    {
        public abstract int Priority { get; }

        protected override void OnCompose(ScreenCompositor<ScreenLayer> compositor) => compositor.AddLayer<LayerN>();
    }

    public sealed class P1 : PriorityScreen { public override int Priority => 1; }
    public sealed class P2 : PriorityScreen { public override int Priority => 2; }
    public sealed class P3 : PriorityScreen { public override int Priority => 3; }
}
