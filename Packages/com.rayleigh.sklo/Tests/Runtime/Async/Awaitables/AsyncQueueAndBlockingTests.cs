// Generated from Tests/Runtime/Async/Tasks/AsyncQueueAndBlockingTests.cs by Tools/sync-flavours.sh.
// Edit that file and rerun the script instead of this one.

using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Rayleigh.Sklo.Async.Awaitables;
using UnityEngine.TestTools;

namespace Rayleigh.Sklo.Tests.Async.Awaitables
{
    public sealed class AsyncQueueAndBlockingTests : AsyncTestBase
    {
        [UnityTest]
        public IEnumerator ModalBlocksMainUntilIdle_OtherGroupsAreIndependent()
        {
            var (main, modals, overlays) = Manager.AddDefaultGroups();
            var a = main.SwitchTo<ScreenA>().Track();
            yield return WaitFor(a);
            AssertSucceeded(a);

            Gates.Arm("ScreenB.Show");
            var push = modals.Push<ScreenB>().Track();
            Assert.IsTrue(main.IsBlocked, "A modal that is showing blocks main.");
            AssertFailed<InvalidOperationException>(main.SwitchTo<ScreenC>().Track());
            AssertFailed<InvalidOperationException>(main.Hide().Track());

            // Groups that are not blocked work as usual.
            var overlay = overlays.Show<ScreenC>().Track();
            yield return WaitFor(overlay);
            AssertSucceeded(overlay);

            Gates.Release("ScreenB.Show");
            yield return WaitFor(push);
            AssertSucceeded(push);
            Assert.IsTrue(main.IsBlocked, "A displayed modal blocks main.");

            Gates.Arm("ScreenB.Hide");
            var pop = modals.Pop().Track();
            Assert.IsTrue(modals.IsEmpty);
            Assert.IsTrue(main.IsBlocked, "A modal that is hiding blocks main.");
            Gates.Release("ScreenB.Hide");
            yield return WaitFor(pop);
            AssertSucceeded(pop);
            Assert.IsFalse(main.IsBlocked);

            var c = main.SwitchTo<ScreenC>().Track();
            yield return WaitFor(c);
            AssertSucceeded(c);
            // The rejected operations didn't change the history.
            var back = main.Back().Track();
            yield return WaitFor(back);
            Assert.AreSame(Result(a), Result(back));
            Assert.IsFalse(main.CanGoBack);
        }

        [UnityTest]
        public IEnumerator OperationsInOtherGroupsCanStartFromCallbacks()
        {
            var (_, modals, overlays) = Manager.AddDefaultGroups();
            Op<ScreenC> overlay = null;
            Op<ScreenB> nested = null;
            Calls.Started = call =>
            {
                if (call.Name != "ScreenA.Show")
                    return;
                overlay = overlays.Show<ScreenC>().Track();
                nested = modals.Push<ScreenB>().Track();
            };

            var push = modals.Push<ScreenA>().Track();
            yield return WaitFor(() => push.IsCompleted && overlay.IsCompleted);
            AssertSucceeded(push);
            AssertSucceeded(overlay);
            AssertFailed<InvalidOperationException>(nested);
            Assert.AreEqual(1, modals.Screens.Count);
        }

        [UnityTest]
        public IEnumerator Queue_ShowsOneScreenAtATimeByPriority()
        {
            var modals = Manager.AddStack();
            var queue = Manager.AddQueue(modals);
            var shown = new List<string>();
            modals.AfterScreenShow += screen => shown.Add(screen.GetType().Name);

            Gates.Arm("ScreenA.Show");
            queue.Enqueue<ScreenA>();
            // The target was ready, so the screen is shown immediately.
            Assert.IsInstanceOf<ScreenA>(modals.Top);
            queue.Enqueue<ScreenB>(priority: 1);
            queue.Enqueue<ScreenC>(priority: 5);
            queue.Enqueue<P1>(priority: 5);
            Gates.Release("ScreenA.Show");
            yield return WaitFor(() => !modals.IsBusy);
            Assert.AreEqual(1, modals.Screens.Count, "The next screen waits until the previous one is hidden.");

            Gates.Arm("ScreenA.Hide");
            var pop = modals.Pop().Track();
            yield return Frames();
            Assert.IsTrue(modals.IsEmpty, "The next screen waits until the hide finishes.");
            Gates.Release("ScreenA.Hide");
            yield return WaitFor(pop);
            AssertSucceeded(pop);

            for (var i = 0; i < 3; i++)
            {
                yield return WaitFor(() => modals.Screens.Count == 1 && !modals.IsBusy);
                var next = modals.Pop().Track();
                yield return WaitFor(next);
                AssertSucceeded(next);
            }

            Assert.IsTrue(modals.IsIdle);
            CollectionAssert.AreEqual(new[] { "ScreenA", "ScreenC", "P1", "ScreenB" }, shown);
        }

        [UnityTest]
        public IEnumerator Queue_EnqueuedFromOnHideOfLastScreen_ShownAfterHide()
        {
            var modals = Manager.AddStack();
            var queue = Manager.AddQueue(modals);
            var push = modals.Push<ScreenA>().Track();
            yield return WaitFor(push);
            AssertSucceeded(push);

            Gates.Arm("ScreenA.Hide");
            Calls.Started = call =>
            {
                if (call.Name == "ScreenA.Hide")
                    queue.Enqueue<ScreenB>();
            };
            var pop = modals.Pop().Track();
            Assert.IsTrue(modals.IsEmpty, "The request is queued, because the stack is not idle yet.");
            Gates.Release("ScreenA.Hide");
            yield return WaitFor(pop);
            AssertSucceeded(pop);
            Assert.IsInstanceOf<ScreenB>(modals.Top);
        }

        [UnityTest]
        public IEnumerator Queue_OnBlockedGroup_WaitsUntilBlockerQueuesAreResolved()
        {
            var (main, modals, _) = Manager.AddDefaultGroups();
            var mainQueue = Manager.AddQueue(main);
            var modalQueue = Manager.AddQueue(modals);

            modalQueue.Enqueue<ScreenA>();
            modalQueue.Enqueue<ScreenB>();
            mainQueue.Enqueue<ScreenC>();
            yield return WaitFor(() => !modals.IsBusy);
            Assert.IsInstanceOf<ScreenA>(modals.Top);
            Assert.IsTrue(main.IsEmpty);

            // The modal stack shows its next queued screen first, so main stays blocked.
            var pop = modals.Pop().Track();
            yield return WaitFor(pop);
            AssertSucceeded(pop);
            Assert.IsInstanceOf<ScreenB>(modals.Top);
            Assert.IsTrue(main.IsEmpty);

            yield return WaitFor(() => !modals.IsBusy);
            var pop2 = modals.Pop().Track();
            yield return WaitFor(pop2);
            AssertSucceeded(pop2);
            Assert.IsInstanceOf<ScreenC>(main.Current);
        }

        [UnityTest]
        public IEnumerator Queues_TargetingSameGroup_FirstAddedIsResolvedFirst()
        {
            var modals = Manager.AddStack();
            var first = Manager.AddQueue(modals);
            var second = Manager.AddQueue(modals);
            var push = modals.Push<ScreenA>().Track();
            yield return WaitFor(push);
            AssertSucceeded(push);

            second.Enqueue<ScreenB>(priority: 10);
            first.Enqueue<ScreenC>();
            var pop = modals.Pop().Track();
            yield return WaitFor(pop);
            AssertSucceeded(pop);
            Assert.IsInstanceOf<ScreenC>(modals.Top);

            yield return WaitFor(() => !modals.IsBusy);
            var pop2 = modals.Pop().Track();
            yield return WaitFor(pop2);
            AssertSucceeded(pop2);
            Assert.IsInstanceOf<ScreenB>(modals.Top);
        }

        [UnityTest]
        public IEnumerator Queue_ReportsFailedShows_AndPassesArgs()
        {
            var modals = Manager.AddStack();
            var queue = Manager.AddQueue(modals);
            var failures = new List<(AsyncScreen Screen, Exception Exception)>();
            queue.ShowFailed += (screen, exception) => failures.Add((screen, exception));

            // Composing fails, so the screen is not shown.
            queue.Enqueue<FailingScreen>();
            yield return WaitFor(() => failures.Count == 1);
            Assert.IsInstanceOf<FailingScreen>(failures[0].Screen);
            Assert.IsInstanceOf<InvalidOperationException>(failures[0].Exception);
            Assert.IsTrue(modals.IsIdle);
            Assert.AreEqual(Provider.Created, Provider.Released);

            // A callback fails, so the screen is shown and the error is reported.
            queue.Enqueue<ThrowingScreen>();
            yield return WaitFor(() => failures.Count == 2);
            Assert.IsInstanceOf<InvalidOperationException>(failures[1].Exception);
            Assert.IsInstanceOf<ThrowingScreen>(modals.Top);
            Assert.IsFalse(modals.IsBusy);

            Assert.Throws<InvalidOperationException>(() => queue.Enqueue<ArgScreen>(), "Arguments are missing.");

            Calls.Reset();
            queue.Enqueue<ArgScreen, string>("queued");
            var pop = modals.Pop().Track();
            yield return WaitFor(pop);
            AssertSucceeded(pop);
            Assert.IsInstanceOf<ArgScreen>(modals.Top);
            CollectionAssert.Contains(Calls.Names, "ArgLayer.Show(queued)");
            Assert.AreEqual(2, failures.Count);
        }
    }
}
