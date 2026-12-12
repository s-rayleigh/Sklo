// Generated from Tests/Runtime/Async/Tasks/AsyncCancellationTests.cs by Tools/sync-flavours.sh.
// Edit that file and rerun the script instead of this one.

using System;
using System.Collections;
using System.Linq;
using System.Threading;
using NUnit.Framework;
using Rayleigh.Sklo.Screens;
using UnityEngine.TestTools;

namespace Rayleigh.Sklo.Tests.Async.Awaitables
{
    /// <summary>
    /// Cancellation makes the callbacks of screens and layers finish immediately, but the operation still happens.
    /// </summary>
    /// <remarks>
    /// Most tests hold every callback with <see cref="Gates.ArmAll"/>, so a callback finishes only if its token
    /// is canceled.
    /// </remarks>
    public sealed class AsyncCancellationTests : AsyncTestBase
    {
        private static readonly CancellationToken Canceled = new(true);

        [UnityTest]
        public IEnumerator CancelingToken_MakesPendingCallbacksFinish_OperationStillHappens()
        {
            var main = Manager.AddSlot();
            var events = RecordEvents(main);
            Gates.ArmAll();
            using var source = new CancellationTokenSource();

            var show = main.SwitchTo<ScreenA>(cancellationToken: source.Token).Track();
            yield return Frames();
            Assert.IsFalse(show.IsCompleted);
            Assert.AreEqual(3, Calls.All.Count);
            Assert.IsTrue(Calls.All.All(call => !call.CanceledAtStart && !call.Finished));

            source.Cancel();
            yield return WaitFor(show);
            var screen = Result(show);
            Assert.IsTrue(Calls.All.All(call => call.Finished && call.Token.IsCancellationRequested));
            Assert.AreSame(screen, main.Current);
            Assert.AreEqual(ScreenStatus.Shown, screen.Status);
            CollectionAssert.AreEqual(new[] { "ScreenA.AfterShow" }, events);
        }

        [UnityTest]
        public IEnumerator CanceledToken_ReachesEveryCallback_Slot()
        {
            var main = Manager.AddSlot();
            Gates.ArmAll();

            var a = main.SwitchTo<ScreenA>(cancellationToken: Canceled).Track();
            yield return WaitFor(a);
            AssertSucceeded(a);
            var b = main.SwitchTo<ScreenB>(cancellationToken: Canceled).Track();
            yield return WaitFor(b);
            AssertSucceeded(b);
            var back = main.Back(Canceled).Track();
            yield return WaitFor(back);
            Assert.AreSame(Result(a), Result(back));
            var hide = main.Hide(Canceled).Track();
            yield return WaitFor(hide);
            AssertSucceeded(hide);

            Assert.IsTrue(main.IsIdle);
            AssertAllCallbacksCanceled();
            CollectionAssert.IsSubsetOf(
                new[] { "ScreenA.Show", "ScreenA.Hide", "LayerA.Show", "LayerA.Transition", "LayerA.Hide", "LayerN.Hide" },
                Calls.Names);
        }

        [UnityTest]
        public IEnumerator CanceledToken_ReachesEveryCallback_Stack()
        {
            var modals = Manager.AddStack();
            Gates.ArmAll();

            var a = modals.Push<ScreenA>(Canceled).Track();
            yield return WaitFor(a);
            AssertSucceeded(a);
            var b = modals.Push<ScreenB>(Canceled).Track();
            yield return WaitFor(b);
            AssertSucceeded(b);
            var replace = modals.Replace<ScreenA>(Canceled).Track();
            yield return WaitFor(replace);
            AssertSucceeded(replace);
            var pop = modals.Pop(Canceled).Track();
            yield return WaitFor(pop);
            AssertSucceeded(pop);
            var c = modals.Push<ScreenC>(Canceled).Track();
            yield return WaitFor(c);
            AssertSucceeded(c);
            var hideAll = modals.HideAll(Canceled).Track();
            yield return WaitFor(hideAll);
            AssertSucceeded(hideAll);

            Assert.IsTrue(modals.IsIdle);
            AssertAllCallbacksCanceled();
            CollectionAssert.IsSubsetOf(
                new[] { "ScreenB.Hide", "ScreenC.Hide", "LayerA.Transition", "LayerB.Hide", "LayerN.Show" },
                Calls.Names);
        }

        [UnityTest]
        public IEnumerator CanceledToken_ReachesEveryCallback_Set()
        {
            var overlays = Manager.AddSet();
            Gates.ArmAll();

            var a = overlays.Show<ScreenA>(Canceled).Track();
            yield return WaitFor(a);
            var b = overlays.Show<ScreenB>(Canceled).Track();
            yield return WaitFor(b);
            var c = overlays.Show<ScreenC>(Canceled).Track();
            yield return WaitFor(c);
            var hide = overlays.Hide(Result(a), Canceled).Track();
            yield return WaitFor(hide);
            AssertSucceeded(hide);
            var hideSelf = Result(b).Hide(Canceled).Track();
            yield return WaitFor(hideSelf);
            AssertSucceeded(hideSelf);
            var hideAll = overlays.HideAll(Canceled).Track();
            yield return WaitFor(hideAll);
            AssertSucceeded(hideAll);

            Assert.IsTrue(overlays.IsIdle);
            AssertAllCallbacksCanceled();
            // Shown: 3 + 3 + 2, hidden: the same.
            Assert.AreEqual(16, Calls.All.Count);
        }

        [UnityTest]
        public IEnumerator CancelingOneOperation_DoesNotAffectOthers()
        {
            var overlays = Manager.AddSet();
            Gates.ArmAll();
            using var source = new CancellationTokenSource();

            var a = overlays.Show<ScreenA>(source.Token).Track();
            var b = overlays.Show<ScreenB>().Track();
            var screenB = overlays.Screens[1];
            source.Cancel();
            yield return WaitFor(a);
            AssertSucceeded(a);
            yield return Frames();
            Assert.IsFalse(b.IsCompleted);
            var callsOfB = Calls.All.Where(call => call.Screen == screenB).ToArray();
            Assert.AreEqual(3, callsOfB.Length);
            Assert.IsTrue(callsOfB.All(call => !call.Finished && !call.Token.IsCancellationRequested));

            Gates.ReleaseAll();
            yield return WaitFor(b);
            AssertSucceeded(b);
        }

        [UnityTest]
        public IEnumerator CallbacksThrowingOnCancellation_OperationCompletesAndRethrows()
        {
            var modals = Manager.AddStack();
            var events = RecordEvents(modals);
            Gates.ArmAll();
            Gates.ThrowOnCancel = true;

            var push = modals.Push<ScreenA>(Canceled).Track();
            yield return WaitFor(push);
            AssertFailed<OperationCanceledException>(push);
            // The screen is shown anyway and the group can start the next operation.
            Assert.IsInstanceOf<ScreenA>(modals.Top);
            Assert.IsFalse(modals.IsBusy);
            CollectionAssert.AreEqual(new[] { "ScreenA.AfterShow" }, events);

            var pop = modals.Pop(Canceled).Track();
            yield return WaitFor(pop);
            AssertFailed<OperationCanceledException>(pop);
            Assert.IsTrue(modals.IsIdle);
            CollectionAssert.AreEqual(new[] { "ScreenA.AfterShow", "ScreenA.AfterHide" }, events);
            Assert.AreEqual(Provider.Created, Provider.Released);
        }

        [UnityTest]
        public IEnumerator FailingCallback_OperationCompletesAndRethrows()
        {
            var main = Manager.AddSlot();
            var show = main.SwitchTo<ThrowingScreen>().Track();
            yield return WaitFor(show);
            AssertFailed<InvalidOperationException>(show);
            Assert.IsInstanceOf<ThrowingScreen>(main.Current);
            Assert.IsFalse(main.IsBusy);

            var next = main.SwitchTo<ScreenA>().Track();
            yield return WaitFor(next);
            AssertSucceeded(next);
            Assert.IsTrue(main.CanGoBack);
        }

        [UnityTest]
        public IEnumerator CanceledFailingAndRunningCallbacks_OperationWaitsForAllAndRethrowsTheFailure()
        {
            var modals = Manager.AddStack();
            var events = RecordEvents(modals);
            Gates.Arm("ScreenA.Show", "LayerA.Show", "LayerN.Show");

            var push = modals.Push<ScreenA>().Track();
            yield return Frames();
            // The canceled callback comes before the failing one.
            CollectionAssert.AreEqual(new[] { "ScreenA.Show", "LayerA.Show", "LayerN.Show" }, Calls.Names);
            Gates.Cancel("ScreenA.Show");
            Gates.Fail("LayerA.Show");
            yield return Frames();
            Assert.IsFalse(push.IsCompleted);
            Assert.IsTrue(modals.IsBusy);
            CollectionAssert.IsEmpty(events);

            Gates.Release("LayerN.Show");
            yield return WaitFor(push);
            // The failure is rethrown, not the cancellation.
            AssertFailed<InvalidOperationException>(push);
            Assert.AreEqual("LayerA.Show failed.", push.Exception.Message);
            Assert.IsTrue(Calls.All.Single(call => call.Name == "LayerN.Show").Finished);
            Assert.IsInstanceOf<ScreenA>(modals.Top);
            Assert.IsFalse(modals.IsBusy);
            CollectionAssert.AreEqual(new[] { "ScreenA.AfterShow" }, events);

            var pop = modals.Pop().Track();
            yield return WaitFor(pop);
            AssertSucceeded(pop);
            Assert.IsTrue(modals.IsIdle);
            Assert.AreEqual(Provider.Created, Provider.Released);
        }

        [UnityTest]
        public IEnumerator DestroyWithCanceledToken_CancelsOperationInProgress()
        {
            var modals = Manager.AddStack();
            Gates.ArmAll();

            // The caller's token can't be canceled, the destroy cancels the callbacks.
            var push = modals.Push<ScreenA>().Track();
            var destroy = modals.DestroyAsync(Canceled).Track();
            yield return WaitFor(() => push.IsCompleted && destroy.IsCompleted);
            AssertSucceeded(push);
            AssertSucceeded(destroy);

            CollectionAssert.IsSubsetOf(new[] { "ScreenA.Show", "ScreenA.Hide" }, Calls.Names);
            Assert.IsTrue(Calls.All.All(call => call.Finished && call.Token.IsCancellationRequested));
            CollectionAssert.DoesNotContain(Manager.Groups, modals);
            Assert.AreEqual(Provider.Created, Provider.Released);
        }

        [UnityTest]
        public IEnumerator CancelingDestroyToken_MakesHideCallbacksFinish()
        {
            var modals = Manager.AddStack();
            var push = modals.Push<ScreenA>().Track();
            yield return WaitFor(push);
            AssertSucceeded(push);

            Gates.ArmAll();
            using var source = new CancellationTokenSource();
            var destroy = modals.DestroyAsync(source.Token).Track();
            yield return Frames();
            Assert.IsFalse(destroy.IsCompleted);

            source.Cancel();
            yield return WaitFor(destroy);
            AssertSucceeded(destroy);
            Assert.IsTrue(Calls.All.All(call => call.Finished));
            CollectionAssert.DoesNotContain(Manager.Groups, modals);
            Assert.AreEqual(Provider.Created, Provider.Released);
        }

        private static void AssertAllCallbacksCanceled()
        {
            Assert.IsNotEmpty(Calls.All);
            foreach (var call in Calls.All)
                Assert.IsTrue(call.CanceledAtStart && call.Finished, $"{call} was not canceled.");
        }
    }
}
