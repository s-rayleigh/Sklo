using System.Threading;
using System.Threading.Tasks;
using Rayleigh.Sklo.Async.Tasks;

namespace Rayleigh.Sklo.Tests
{
    public sealed class AsyncLayerA : AsyncScreenLayer<AsyncLayerA, AsyncViewA>
    {
        public static TaskCompletionSource<bool> Gate;

        protected override async Task OnShow(CancellationToken cancellationToken)
        {
            if (Gate is not null)
            {
                using (cancellationToken.Register(() => Gate.TrySetResult(true)))
                    await Gate.Task;
            }
        }
    }

    public sealed class AsyncScreenA : AsyncScreen
    {
        protected override void OnCompose(ScreenCompositor<AsyncScreenLayer> compositor) =>
            compositor.AddLayer<AsyncLayerA>();
    }

    public sealed class AsyncScreenB : AsyncScreen
    {
        protected override void OnCompose(ScreenCompositor<AsyncScreenLayer> compositor) =>
            compositor.AddLayer<AsyncLayerA>();
    }
}
