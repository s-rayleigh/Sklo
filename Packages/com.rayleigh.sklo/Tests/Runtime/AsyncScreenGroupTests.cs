using System.Collections;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Rayleigh.Sklo.Async.Tasks;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rayleigh.Sklo.Tests
{
    public sealed class AsyncScreenGroupTests : ScreenGroupTestBase
    {
        [UnityTest]
        public IEnumerator QueueAndDestroy()
        {
            var manager = new AsyncScreenManager(Provider, (RectTransform)Root.transform);
            var (main, modals, _) = manager.AddDefaultGroups();
            var queue = manager.AddQueue(modals);

            AsyncLayerA.Gate = new TaskCompletionSource<bool>();
            queue.Enqueue<AsyncScreenA>();
            Assert.IsTrue(modals.IsBusy);
            queue.Enqueue<AsyncScreenB>();
            Assert.AreEqual(1, modals.Screens.Count);
            Assert.IsTrue(main.IsBlocked);

            var gate = AsyncLayerA.Gate;
            AsyncLayerA.Gate = null;
            gate.SetResult(true);
            yield return null;
            Assert.IsFalse(modals.IsBusy);

            var pop = modals.Pop();
            while (!pop.IsCompleted)
                yield return null;
            Assert.IsNull(pop.Exception);
            Assert.IsInstanceOf<AsyncScreenB>(modals.Top);

            // Destroy waits for the running operation and cancels its callbacks.
            AsyncLayerA.Gate = new TaskCompletionSource<bool>();
            var show = main.SwitchTo<AsyncScreenA>();
            Assert.IsTrue(show.IsFaulted, "main is blocked by modals");
            var push = modals.Push<AsyncScreenA>();
            Assert.IsTrue(modals.IsBusy);
            var push2 = modals.Push<AsyncScreenA>();
            Assert.IsTrue(push2.IsFaulted, "stack is busy");
            var destroy = modals.DestroyAsync(new CancellationToken(true));
            while (!destroy.IsCompleted)
                yield return null;
            Assert.IsNull(destroy.Exception);
            Assert.IsTrue(push.IsCompleted);
            Assert.IsNull(push.Exception);
            Assert.IsFalse(manager.Groups.Contains(modals));
            Assert.IsFalse(main.IsBlocked);
            AsyncLayerA.Gate = null;

            var shown = main.SwitchTo<AsyncScreenA>();
            while (!shown.IsCompleted)
                yield return null;
            Assert.IsNull(shown.Exception);
            manager.Dispose();
            yield return null;
            Assert.AreEqual(0, manager.Groups.Count);
            Assert.AreEqual(Provider.Created, Provider.Released);
        }
    }
}
