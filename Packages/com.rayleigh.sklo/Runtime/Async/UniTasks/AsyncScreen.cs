// Generated from Runtime/Async/Tasks/AsyncScreen.cs by Tools/sync-flavours.sh.
// Edit that file and rerun the script instead of this one.

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Rayleigh.Sklo.Screens;

namespace Rayleigh.Sklo.Async.UniTasks
{
    public abstract class AsyncScreen : BaseScreen<AsyncScreenLayer>, IAsyncScreen<UniTask>
    {
        /// <summary>
        /// Hides the screen from its group: in a slot it hides the current screen, in a stack it pops,
        /// in a set it hides this screen.
        /// </summary>
        /// <param name="cancellationToken">Makes the callbacks finish immediately.</param>
        /// <exception cref="InvalidOperationException">
        /// The screen is not displayed, or it is in a stack and it is not the top screen.
        /// </exception>
        public UniTask Hide(CancellationToken cancellationToken = default) =>
            GroupInternal is IAsyncScreenGroup group
                ? group.HideScreen(this, cancellationToken)
                : throw new InvalidOperationException("The screen is not displayed in a group.");

        internal UniTask NotifyShown(CancellationToken cancellationToken)
        {
            Displayed = true;
            return OnShow(cancellationToken);
        }

        internal UniTask NotifyHidden(CancellationToken cancellationToken)
        {
            Displayed = false;
            return OnHide(cancellationToken);
        }
        
        /// <summary>
        /// Called when the screen is being shown. Override it to play an appearance animation
        /// or run other asynchronous show logic.
        /// </summary>
        /// <remarks>
        /// The screen group awaits this together with the other screen and layer hooks of the same operation
        /// and completes the operation once all of them finish.
        /// </remarks>
        /// <param name="cancellationToken">
        /// Canceled when the caller wants the operation to finish immediately. It may already be canceled
        /// when this method is called. On cancellation, skip any remaining animations, put the screen into
        /// its final shown state and return normally. Throwing <see cref="System.OperationCanceledException"/>
        /// is allowed, but the screen group completes the operation anyway and rethrows the exception
        /// to its caller, so leave the screen in that state before throwing.
        /// </param>
        protected virtual UniTask OnShow(CancellationToken cancellationToken) => Flavour.Completed();

        /// <summary>
        /// Called when the screen is being hidden. Override it to play a disappearance animation
        /// or run other asynchronous hide logic.
        /// </summary>
        /// <remarks>
        /// The screen group awaits this together with the other screen and layer hooks of the same operation
        /// and completes the operation once all of them finish.
        /// </remarks>
        /// <param name="cancellationToken">
        /// Canceled when the caller wants the operation to finish immediately. It may already be canceled
        /// when this method is called. On cancellation, skip any remaining animations, put the screen into
        /// its final hidden state and return normally. Throwing <see cref="System.OperationCanceledException"/>
        /// is allowed, but the screen group completes the operation anyway and rethrows the exception
        /// to its caller, so leave the screen in that state before throwing.
        /// </param>
        protected virtual UniTask OnHide(CancellationToken cancellationToken) => Flavour.Completed();
        
        UniTask IAsyncScreen<UniTask>.NotifyHidden(CancellationToken cancellationToken) => NotifyHidden(cancellationToken);
        UniTask IAsyncScreen<UniTask>.NotifyShown(CancellationToken cancellationToken) => NotifyShown(cancellationToken);
    }
}
