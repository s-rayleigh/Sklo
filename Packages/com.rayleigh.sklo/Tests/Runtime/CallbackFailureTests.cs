using System;
using System.Collections.Generic;
using NUnit.Framework;
using Rayleigh.Sklo.Callbacks;
using Rayleigh.Sklo.ScreenManagers;
using Rayleigh.Sklo.Screens;

namespace Rayleigh.Sklo.Tests
{
    /// <summary>
    /// A callback that throws doesn't stop the others. Failures are reported through the failure events once the
    /// operation has ended, and the caller gets the first one.
    /// </summary>
    public sealed class CallbackFailureTests : ScreenGroupTestBase
    {
        [Test]
        public void FailingCallbacks_OthersStillRun_FailuresReportedAndFirstRethrown()
        {
            var main = Manager.AddSlot();
            var screenFailures = new List<ScreenCallbackFailure>();
            var layerFailures = new List<LayerCallbackFailure>();
            var managerFailures = new List<string>();
            var events = new List<string>();
            main.ScreenCallbackFailed += screenFailures.Add;
            main.LayerCallbackFailed += layerFailures.Add;
            Manager.ScreenCallbackFailed += f => managerFailures.Add(f.Screen.GetType().Name);
            Manager.LayerCallbackFailed += f => managerFailures.Add(f.Layer.GetType().Name);
            main.AfterScreenShow += s => events.Add($"{s.GetType().Name}.AfterShow");

            var old = main.SwitchTo<LoggingScreen>();
            var oldLayerN = old.N;
            Log.Entries.Clear();
            Log.Faults.UnionWith(new[] { "LoggingScreen.Hide", "LayerN.Hide", "LayerB.Show" });

            var ex = Assert.Throws<InvalidOperationException>(() => main.SwitchTo<ScreenAB>());
            Assert.AreEqual("LoggingScreen.Hide failed.", ex.Message);
            // Every callback ran, in the usual order.
            CollectionAssert.AreEqual(new[] { "LoggingScreen.Hide", "LayerN.Hide", "LayerA.Transition", "LayerB.Show" },
                Log.Entries);

            Assert.AreEqual(1, screenFailures.Count);
            Assert.AreEqual(CallbackKind.Hide, screenFailures[0].CallbackKind);
            Assert.AreSame(main, screenFailures[0].ScreenGroup);
            Assert.AreSame(old, screenFailures[0].Screen);
            Assert.AreSame(ex, screenFailures[0].Exception);

            Assert.AreEqual(2, layerFailures.Count);
            Assert.AreEqual(CallbackKind.Hide, layerFailures[0].CallbackKind);
            Assert.AreSame(oldLayerN, layerFailures[0].Layer);
            // The hidden layer is already released.
            Assert.IsNull(layerFailures[0].Layer.Screen);
            Assert.AreEqual("LayerN.Hide failed.", layerFailures[0].Exception.Message);
            Assert.AreEqual(CallbackKind.Show, layerFailures[1].CallbackKind);
            Assert.IsInstanceOf<LayerB>(layerFailures[1].Layer);
            Assert.AreSame(main.Current, layerFailures[1].Layer.Screen);

            CollectionAssert.AreEqual(new[] { "LoggingScreen", "LayerN", "LayerB" }, managerFailures);

            // The operation completed.
            Assert.IsInstanceOf<ScreenAB>(main.Current);
            Assert.IsFalse(main.IsBusy);
            Assert.AreEqual(ScreenStatus.InHistory, old.Status);
            CollectionAssert.AreEqual(new[] { "LoggingScreen.AfterShow", "ScreenAB.AfterShow" }, events);
            Log.Faults.Clear();
            main.Hide();
            Assert.AreEqual(Provider.Created, Provider.Released);
        }

        [Test]
        public void Handlers_RunAfterOperationEnds_BeforeQueuesShowTheNextScreen()
        {
            var modals = Manager.AddStack();
            var queue = Manager.AddQueue(modals);
            var showFailures = new List<Exception>();
            queue.ShowFailed += (_, e) => showFailures.Add(e);
            bool? busyInHandler = null;
            Exception reported = null;
            modals.ScreenCallbackFailed += failure =>
            {
                busyInHandler = modals.IsBusy;
                reported = failure.Exception;
                // Hide the broken screen.
                modals.Pop();
            };

            modals.Push<ScreenN>();
            queue.Enqueue<LoggingScreen>();
            queue.Enqueue<OtherN>();
            Log.Faults.Add("LoggingScreen.Show");

            // The queue shows the failing screen, the handler hides it, and only then the queue shows the next one.
            modals.Pop();
            Assert.IsFalse(busyInHandler);
            Assert.IsNotNull(reported);
            Assert.AreEqual(1, modals.Screens.Count);
            Assert.IsInstanceOf<OtherN>(modals.Top);
            // The queue gets the same exception.
            Assert.AreEqual(1, showFailures.Count);
            Assert.AreSame(reported, showFailures[0]);
        }

        [Test]
        public void HandlerExceptions_DoNotStopOtherHandlers_AndAreRethrownAfterCallbackFailures()
        {
            var main = Manager.AddSlot();
            var managerCalled = false;
            main.ScreenCallbackFailed += _ => throw new ArgumentException("handler failed");
            Manager.ScreenCallbackFailed += _ => managerCalled = true;
            Log.Faults.Add("LoggingScreen.Show");

            var ex = Assert.Throws<InvalidOperationException>(() => main.SwitchTo<LoggingScreen>());
            Assert.AreEqual("LoggingScreen.Show failed.", ex.Message);
            Assert.IsTrue(managerCalled);
            Assert.IsInstanceOf<LoggingScreen>(main.Current);
            Assert.IsFalse(main.IsBusy);
        }

        [Test]
        public void AfterEventHandlerException_IsRethrownOnceOperationEnds()
        {
            var main = Manager.AddSlot();
            main.AfterScreenShow += _ => throw new ArgumentException("handler failed");

            Assert.Throws<ArgumentException>(() => main.SwitchTo<ScreenN>());
            Assert.IsInstanceOf<ScreenN>(main.Current);
            Assert.IsFalse(main.IsBusy);
        }
    }
}
