// Generated from Tests/Runtime/Async/Tasks/AsyncCallbackFailureTests.cs by Tools/sync-flavours.sh.
// Edit that file and rerun the script instead of this one.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using NUnit.Framework;
using Rayleigh.Sklo.Callbacks;
using Rayleigh.Sklo.ScreenGroups;
using UnityEngine.TestTools;

namespace Rayleigh.Sklo.Tests.Async.Awaitables
{
    /// <summary>
    /// Failed callbacks are reported through the failure events once the operation has ended, and the caller gets
    /// the first failure. Cancellations requested through the token are not failures.
    /// </summary>
    public sealed class AsyncCallbackFailureTests : AsyncTestBase
    {
        private static readonly CancellationToken Canceled = new(true);

        private List<ScreenCallbackFailure> _screenFailures;
        private List<LayerCallbackFailure> _layerFailures;
        private int _managerFailures;

        private void RecordFailures(IScreenGroup group)
        {
            _screenFailures = new List<ScreenCallbackFailure>();
            _layerFailures = new List<LayerCallbackFailure>();
            _managerFailures = 0;
            group.ScreenCallbackFailed += _screenFailures.Add;
            group.LayerCallbackFailed += _layerFailures.Add;
            Manager.ScreenCallbackFailed += _ => _managerFailures++;
            Manager.LayerCallbackFailed += _ => _managerFailures++;
        }

        [UnityTest]
        public IEnumerator FailedCallbacks_ReportedOnceOperationEnds_FailureRethrown()
        {
            var modals = Manager.AddStack();
            RecordFailures(modals);
            Gates.Arm("ScreenA.Show", "LayerA.Show", "LayerN.Show");

            var push = modals.Push<ScreenA>().Track();
            yield return Frames();
            // Canceled without a canceled token, so it's a failure.
            Gates.Cancel("ScreenA.Show");
            Gates.Fail("LayerA.Show");
            yield return Frames();
            Assert.IsFalse(push.IsCompleted);
            CollectionAssert.IsEmpty(_screenFailures);
            CollectionAssert.IsEmpty(_layerFailures);

            Gates.Release("LayerN.Show");
            yield return WaitFor(push);
            // The failure takes priority over the cancellation.
            AssertFailed<InvalidOperationException>(push);

            Assert.AreEqual(1, _screenFailures.Count);
            Assert.AreEqual(CallbackKind.Show, _screenFailures[0].CallbackKind);
            Assert.AreSame(modals, _screenFailures[0].ScreenGroup);
            Assert.AreSame(modals.Top, _screenFailures[0].Screen);
            Assert.IsInstanceOf<OperationCanceledException>(_screenFailures[0].Exception);

            Assert.AreEqual(1, _layerFailures.Count);
            Assert.AreEqual(CallbackKind.Show, _layerFailures[0].CallbackKind);
            Assert.IsInstanceOf<LayerA>(_layerFailures[0].Layer);
            Assert.AreEqual("LayerA.Show failed.", _layerFailures[0].Exception.Message);

            Assert.AreEqual(2, _managerFailures);
            Assert.IsFalse(modals.IsBusy);
        }

        [UnityTest]
        public IEnumerator CallbacksThrowingOnCanceledToken_AreNotReported()
        {
            var modals = Manager.AddStack();
            RecordFailures(modals);
            Gates.ArmAll();
            Gates.ThrowOnCancel = true;

            var push = modals.Push<ScreenA>(Canceled).Track();
            yield return WaitFor(push);
            AssertFailed<OperationCanceledException>(push);
            CollectionAssert.IsEmpty(_screenFailures);
            CollectionAssert.IsEmpty(_layerFailures);
            Assert.AreEqual(0, _managerFailures);
        }

        [UnityTest]
        public IEnumerator CallbackThrowingBeforeReturning_OtherCallbacksAreAwaited()
        {
            var modals = Manager.AddStack();
            RecordFailures(modals);
            Gates.Arm("LayerN.Show");

            var push = modals.Push<EagerThrowingScreen>().Track();
            yield return Frames();
            Assert.IsFalse(push.IsCompleted);
            Assert.IsTrue(modals.IsBusy);

            Gates.Release("LayerN.Show");
            yield return WaitFor(push);
            AssertFailed<InvalidOperationException>(push);
            Assert.AreEqual("eager show failed", push.Exception.Message);
            Assert.IsTrue(Calls.All.Single(call => call.Name == "LayerN.Show").Finished);
            Assert.AreEqual(1, _screenFailures.Count);
            Assert.AreSame(push.Exception, _screenFailures[0].Exception);
            Assert.IsInstanceOf<EagerThrowingScreen>(modals.Top);
            Assert.IsFalse(modals.IsBusy);
        }

        [UnityTest]
        public IEnumerator Handler_CanStartTheNextOperation()
        {
            var modals = Manager.AddStack();
            bool? busyInHandler = null;
            Op pop = null;
            modals.ScreenCallbackFailed += _ =>
            {
                busyInHandler = modals.IsBusy;
                pop = modals.Pop().Track();
            };

            var push = modals.Push<ThrowingScreen>().Track();
            yield return WaitFor(push);
            AssertFailed<InvalidOperationException>(push);
            Assert.IsFalse(busyInHandler);
            yield return WaitFor(pop);
            AssertSucceeded(pop);
            Assert.IsTrue(modals.IsIdle);
        }

        [UnityTest]
        public IEnumerator HandlerExceptions_RethrownToCaller_AfterFailuresButBeforeCancellations()
        {
            var modals = Manager.AddStack();
            var managerCalls = 0;
            modals.ScreenCallbackFailed += _ => throw new ArgumentException("handler failed");
            Manager.ScreenCallbackFailed += _ => managerCalls++;

            // A callback failure takes priority over the handler's exception.
            var push = modals.Push<ThrowingScreen>().Track();
            yield return WaitFor(push);
            AssertFailed<InvalidOperationException>(push);
            Assert.AreEqual(1, managerCalls);

            // The handler's exception takes priority over a cancellation.
            Gates.Arm("ScreenA.Show");
            var next = modals.Push<ScreenA>().Track();
            yield return Frames();
            Gates.Cancel("ScreenA.Show");
            yield return WaitFor(next);
            AssertFailed<ArgumentException>(next);
            Assert.AreEqual(2, managerCalls);
            Assert.IsFalse(modals.IsBusy);
        }

        [UnityTest]
        public IEnumerator Queue_GetsTheSameException()
        {
            var modals = Manager.AddStack();
            RecordFailures(modals);
            var queue = Manager.AddQueue(modals);
            var showFailures = new List<Exception>();
            queue.ShowFailed += (_, exception) => showFailures.Add(exception);

            queue.Enqueue<ThrowingScreen>();
            yield return WaitFor(() => showFailures.Count == 1);
            Assert.AreEqual(1, _screenFailures.Count);
            Assert.AreSame(_screenFailures[0].Exception, showFailures[0]);
        }
    }
}
