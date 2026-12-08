using Rayleigh.Sklo.Layers;
using Rayleigh.Sklo.Screens;

namespace Rayleigh.Sklo.Tests
{
    /// <summary>
    /// Screen composed from a spec like "T0:forest N0 N1": layer names, optionally with keys, back to front.
    /// </summary>
    public sealed class SpecScreen : Screen<string>
    {
        public string Spec => Args;

        protected override void OnCompose(ScreenCompositor<ScreenLayer> compositor, string spec)
        {
            foreach (var token in spec.Split(' '))
            {
                var parts = token.Split(':');
                Add(compositor, parts[0], parts.Length > 1 ? parts[1] : null);
            }
        }

        private static void Add(ScreenCompositor<ScreenLayer> c, string name, string key)
        {
            switch (name)
            {
                case "T0": c.AddLayer<T0>(key); break;
                case "T1": c.AddLayer<T1>(key); break;
                case "N0": c.AddLayer<N0>(key); break;
                case "N1": c.AddLayer<N1>(key); break;
                case "N2": c.AddLayer<N2>(key); break;
                case "N3": c.AddLayer<N3>(key); break;
                case "N4": c.AddLayer<N4>(key); break;
                case "N5": c.AddLayer<N5>(key); break;
                case "N6": c.AddLayer<N6>(key); break;
                case "N7": c.AddLayer<N7>(key); break;
                case "N8": c.AddLayer<N8>(key); break;
                case "N9": c.AddLayer<N9>(key); break;
                default: throw new System.ArgumentException(name);
            }
        }
    }
}
