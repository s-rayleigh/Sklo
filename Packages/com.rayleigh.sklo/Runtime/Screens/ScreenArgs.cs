using System;
using System.Diagnostics.CodeAnalysis;

namespace Rayleigh.Sklo.Screens
{
    internal static class ScreenArgs
    {
        /// <summary>
        /// Creates a screen and passes it the arguments it is shown with.
        /// </summary>
        public static T Create<T, TArgs>(TArgs args) where T : BaseScreen, IScreenWithArgs<TArgs>, new()
        {
            var screen = new T();

            if (screen is not IScreenArgsReceiver<TArgs> receiver)
            {
                throw new InvalidOperationException(
                    $"Screen '{typeof(T).Name}' cannot receive arguments. Inherit a screen base class with " +
                    $"arguments instead of implementing '{nameof(IScreenWithArgs<TArgs>)}' directly.");
            }

            receiver.SetArgs(args);
            return screen;
        }

        public static void ThrowIfMissing([MaybeNull] BaseScreen screen)
        {
            if (screen is IScreenArgsReceiver { HasArgs: false })
            {
                throw new InvalidOperationException(
                    $"Screen '{screen.GetType().Name}' requires arguments." +
                    " Show it with an overload that accepts arguments.");
            }
        }
    }
}
