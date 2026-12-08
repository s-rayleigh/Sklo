using System.Collections;
using NUnit.Framework;
using Rayleigh.Sklo.Async.UniTasks;
using UnityEngine.TestTools;

namespace Rayleigh.Sklo.Tests.Async.UniTasks
{
    /// <summary>
    /// UniTask runs continuations synchronously when a task completes, unlike the Task flavour, which awaits on
    /// Unity's synchronization context and uses asynchronous continuations. So here an operation can end, and the
    /// code waiting for it can continue, inside the call that completed the last callback.
    /// </summary>
    public sealed class UniTaskFlavourTests : AsyncTestBase
    {
        [UnityTest]
        public IEnumerator OperationCompletesInsideTheCallThatCompletesItsLastCallback()
        {
            var modals = Manager.AddStack();
            Gates.Arm("ScreenA.Show");
            var push = modals.Push<ScreenA>().Track();
            Assert.IsFalse(push.IsCompleted);

            Gates.Release("ScreenA.Show");
            AssertSucceeded(push);
            Assert.IsFalse(modals.IsBusy);
            yield break;
        }

        [UnityTest]
        public IEnumerator DestroyWaitingForOperation_ContinuesInsideTheEndOfThatOperation()
        {
            var (main, modals, _) = Manager.AddDefaultGroups();
            var queue = Manager.AddQueue(modals);
            var events = RecordEvents(modals);
            Gates.Arm("ScreenA.Show");
            var push = modals.Push<ScreenA>().Track();
            queue.Enqueue<ScreenB>();
            var destroy = modals.DestroyAsync().Track();
            Assert.IsFalse(destroy.IsCompleted);

            // The destroy continues while the group is still ending the push, and hides the screen.
            Gates.Release("ScreenA.Show");
            AssertSucceeded(push);
            AssertSucceeded(destroy);
            CollectionAssert.AreEqual(new[] { "ScreenA.AfterShow", "ScreenA.AfterHide" }, events);
            CollectionAssert.DoesNotContain(Calls.Names, "ScreenB.Show");
            CollectionAssert.DoesNotContain(Manager.Groups, modals);
            Assert.IsFalse(main.IsBlocked);
            Assert.AreEqual(Provider.Created, Provider.Released);

            // The blocked group works after that.
            var show = main.SwitchTo<ScreenC>().Track();
            AssertSucceeded(show);
            yield break;
        }

        [UnityTest]
        public IEnumerator QueuesResolveInsideTheEndOfTheOperation()
        {
            var (main, modals, _) = Manager.AddDefaultGroups();
            var mainQueue = Manager.AddQueue(main);
            var modalQueue = Manager.AddQueue(modals);
            modalQueue.Enqueue<ScreenA>();
            modalQueue.Enqueue<ScreenB>();
            mainQueue.Enqueue<ScreenC>();
            Assert.IsInstanceOf<ScreenA>(modals.Top);

            // The next modal is shown completely before Pop returns.
            AssertSucceeded(modals.Pop().Track());
            Assert.IsInstanceOf<ScreenB>(modals.Top);
            Assert.IsFalse(modals.IsBusy);
            Assert.IsTrue(main.IsEmpty);

            AssertSucceeded(modals.Pop().Track());
            Assert.IsInstanceOf<ScreenC>(main.Current);
            Assert.IsFalse(main.IsBusy);
            yield break;
        }

        [UnityTest]
        public IEnumerator Dispose_DestroysGroupsBeforeReturning()
        {
            var (main, modals, overlays) = Manager.AddDefaultGroups();
            AssertSucceeded(overlays.Show<ScreenC>().Track());
            Gates.ArmAll();
            var show = main.SwitchTo<ScreenA>().Track();
            var push = modals.Push<ScreenB>().Track();

            Manager.Dispose();
            Assert.AreEqual(0, Manager.Groups.Count);
            AssertSucceeded(show);
            AssertSucceeded(push);
            Assert.AreEqual(Provider.Created, Provider.Released);
            yield break;
        }
    }
}
