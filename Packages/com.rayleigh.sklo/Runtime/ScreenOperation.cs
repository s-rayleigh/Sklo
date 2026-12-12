using System;
using System.Collections.Generic;
using System.Threading;
using Rayleigh.Sklo.Callbacks;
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
        /// Screens hidden by the operation, in the order they are hidden, and the status each one gets when the
        /// operation ends.
        /// </summary>
        public readonly List<(BaseScreen Screen, ScreenStatus FinalStatus)> HiddenScreens = new();

        /// <summary>
        /// Screens that leave the operation without being hidden by it: history entries dropped by a slot and the
        /// shown screen of an aborted operation. They become <see cref="ScreenStatus.Discarded"/> when the operation
        /// ends.
        /// </summary>
        public readonly List<BaseScreen> DiscardedScreens = new();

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

        /// <summary>
        /// The screen shown by the operation, or null. It becomes <see cref="ScreenStatus.Shown"/> when the operation
        /// ends. An aborted operation moves it to <see cref="DiscardedScreens"/>.
        /// </summary>
        public BaseScreen ShownScreen;

        /// <summary>
        /// Exceptions of the callbacks that failed, in the order they were added. Allocated on the first failure.
        /// </summary>
        private List<(OperationCallback Callback, Exception Exception)> _failures;

        /// <summary>
        /// The first <see cref="OperationCanceledException"/> of a callback whose token was canceled. It is not a
        /// failure: it is only rethrown to the caller when no callback failed.
        /// </summary>
        private OperationCanceledException _cancellation;

        private ScreenOperation()
        {
        }

        public static ScreenOperation Get() => Pool.Get();

        public static void Release(ScreenOperation operation) => Pool.Release(operation);

        /// <summary>
        /// Adds the callbacks of the operation to the provided list in the order they are called:
        /// hidden screens, the shown screen, hidden layers, transitional layers,
        /// and then the other layers of the shown screen.
        /// </summary>
        /// <remarks>
        /// Call it once the operation has begun. Returned layers that were not reused are the ones being hidden.
        /// </remarks>
        public void GetCallbacks(List<OperationCallback> callbacks)
        {
            for (var i = 0; i < HiddenScreens.Count; i++)
                callbacks.Add(OperationCallback.ForScreen(CallbackKind.Hide, HiddenScreens[i].Screen));
            if (ShownScreen is not null)
                callbacks.Add(OperationCallback.ForScreen(CallbackKind.Show, ShownScreen));

            for (var i = 0; i < ReturnedLayers.Count; i++)
                callbacks.Add(OperationCallback.ForLayer(CallbackKind.Hide, ReturnedLayers[i]));

            for (var i = 0; i < ShownLayers.Count; i++)
            {
                if (TransitionalLayers.Contains(ShownLayers[i]))
                    callbacks.Add(OperationCallback.ForLayer(CallbackKind.Transition, ShownLayers[i]));
            }

            for (var i = 0; i < ShownLayers.Count; i++)
            {
                if (!TransitionalLayers.Contains(ShownLayers[i]))
                    callbacks.Add(OperationCallback.ForLayer(CallbackKind.Show, ShownLayers[i]));
            }
        }

        /// <summary>
        /// Stores the exception of a callback. An <see cref="OperationCanceledException"/> thrown while the token
        /// of the callback is canceled is kept for the caller only; any other exception is a failure.
        /// </summary>
        /// <param name="callback">The callback that threw.</param>
        /// <param name="exception">The exception thrown by the callback, or by awaiting its task.</param>
        /// <param name="cancellationToken">The token passed to the callback, or none for a sync callback.</param>
        public void AddCallbackException(in OperationCallback callback, Exception exception,
            CancellationToken cancellationToken)
        {
            if (exception is OperationCanceledException canceled && cancellationToken.IsCancellationRequested)
            {
                _cancellation ??= canceled;
                return;
            }

            (_failures ??= ListPool<(OperationCallback, Exception)>.Get()).Add((callback, exception));
        }

        /// <summary>
        /// Takes the stored callback exceptions out of the operation.
        /// </summary>
        /// <param name="failures">
        /// The failed callbacks with their exceptions, in the order they were added, or null if no callback failed.
        /// Release the list to <see cref="ListPool{T}"/> once used.
        /// </param>
        /// <param name="cancellation">
        /// The first <see cref="OperationCanceledException"/> of a callback whose token was canceled, or null.
        /// </param>
        public void TakeCallbackExceptions(out List<(OperationCallback Callback, Exception Exception)> failures,
            out OperationCanceledException cancellation)
        {
            failures = _failures;
            cancellation = _cancellation;
            _failures = null;
            _cancellation = null;
        }

        private void Clear()
        {
            if (_failures is not null)
            {
                ListPool<(OperationCallback, Exception)>.Release(_failures);
                _failures = null;
            }

            _cancellation = null;
            HiddenScreens.Clear();
            DiscardedScreens.Clear();
            HiddenLayers.Clear();
            ReturnedLayers.Clear();
            ShownLayers.Clear();
            TransitionalLayers.Clear();
            ContainersToDestroy.Clear();
            ShownScreen = null;
        }
    }
}
