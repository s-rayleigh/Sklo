using Rayleigh.Sklo.Layers;
using Rayleigh.Sklo.Screens;

namespace Rayleigh.Sklo.Callbacks
{
    /// <summary>
    /// A callback of an operation: a screen's when <see cref="Layer"/> is null, a layer's otherwise.
    /// </summary>
    internal readonly struct OperationCallback
    {
        public readonly CallbackKind Kind;
        public readonly BaseScreen Screen;
        public readonly BaseScreenLayer Layer;

        private OperationCallback(CallbackKind kind, BaseScreen screen, BaseScreenLayer layer)
        {
            Kind = kind;
            Screen = screen;
            Layer = layer;
        }

        public static OperationCallback ForScreen(CallbackKind kind, BaseScreen screen) => new(kind, screen, null);

        public static OperationCallback ForLayer(CallbackKind kind, BaseScreenLayer layer) => new(kind, null, layer);
    }
}
