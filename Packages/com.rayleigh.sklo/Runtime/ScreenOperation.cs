using System.Collections.Generic;
using Rayleigh.Sklo.Layers;
using Rayleigh.Sklo.Screens;
using UnityEngine;
using UnityEngine.Pool;

namespace Rayleigh.Sklo
{
    /// <summary>
    /// State of a single show/hide operation of a screen group, from its Begin to its End.
    /// </summary>
    /// <remarks>
    /// Each operation owns the layers returned by the screens it hides, so operations never share layers.
    /// This replaces the global operation id used before screen groups.
    /// </remarks>
    internal sealed class ScreenOperation
    {
        private static readonly ObjectPool<ScreenOperation> Pool = new(() => new ScreenOperation(),
            actionOnRelease: operation => operation.Clear());

        /// <summary>
        /// Screens hidden by the operation, in the order they are hidden.
        /// </summary>
        public readonly List<BaseScreen> HiddenScreens = new();

        /// <summary>
        /// All layers of the hidden screens, back to front, including the ones reused by the shown screen.
        /// </summary>
        public readonly List<BaseScreenLayer> HiddenLayers = new();

        /// <summary>
        /// Layers returned by the hidden screens that are not reused. Composing the shown screen takes
        /// transitional layers from here; what is left is hidden and released when the operation ends.
        /// </summary>
        public readonly List<BaseScreenLayer> ReturnedLayers = new();

        /// <summary>
        /// Layers of the shown screen, in the order they were added by its compositor (back to front).
        /// </summary>
        public readonly List<BaseScreenLayer> ShownLayers = new();

        /// <summary>
        /// Layers moved from a hidden screen to the shown screen.
        /// </summary>
        public readonly HashSet<BaseScreenLayer> TransitionalLayers = new();

        /// <summary>
        /// Screen containers destroyed when the operation ends.
        /// </summary>
        public readonly List<RectTransform> ContainersToDestroy = new();

        public BaseScreen ShownScreen;

        private ScreenOperation()
        {
        }

        public static ScreenOperation Get() => Pool.Get();

        public static void Release(ScreenOperation operation) => Pool.Release(operation);

        private void Clear()
        {
            HiddenScreens.Clear();
            HiddenLayers.Clear();
            ReturnedLayers.Clear();
            ShownLayers.Clear();
            TransitionalLayers.Clear();
            ContainersToDestroy.Clear();
            ShownScreen = null;
        }
    }
}
