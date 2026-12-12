// Generated from Tests/Runtime/Async/Tasks/AsyncSlotGroupTests.cs by Tools/sync-flavours.sh.
// Edit that file and rerun the script instead of this one.

using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using Rayleigh.Sklo.Screens;
using UnityEngine.TestTools;

namespace Rayleigh.Sklo.Tests.Async.Awaitables
{
    public sealed class AsyncSlotGroupTests : AsyncTestBase
    {
        [UnityTest]
        public IEnumerator SwitchTo_FinishesWhenScreenAndLayerCallbacksFinish()
        {
            var main = Manager.AddSlot();
            var events = RecordEvents(main);
            Gates.Arm("ScreenA.Show", "LayerN.Show");

            var show = main.SwitchTo<ScreenA>().Track();
            var screen = main.Current;
            Assert.IsInstanceOf<ScreenA>(screen);
            Assert.IsTrue(main.IsBusy);
            CollectionAssert.AreEquivalent(new[] { "ScreenA.Show", "LayerA.Show", "LayerN.Show" }, Calls.Names);

            yield return Frames();
            Gates.Release("LayerN.Show");
            yield return Frames();
            Assert.IsFalse(show.IsCompleted, "The screen is still showing.");
            Assert.IsEmpty(events);

            Gates.Release("ScreenA.Show");
            yield return WaitFor(show);
            Assert.AreSame(screen, Result(show));
            Assert.AreEqual(ScreenStatus.Shown, screen.Status);
            Assert.IsFalse(main.IsBusy);
            CollectionAssert.AreEqual(new[] { "ScreenA.AfterShow" }, events);
        }

        [UnityTest]
        public IEnumerator SwitchTo_FinishesWhenHiddenAndTransitionalLayersFinish()
        {
            var main = Manager.AddSlot();
            var show = main.SwitchTo<ScreenA>().Track();
            yield return WaitFor(show);
            var a = Result(show);
            var layerA = a.Layers.OfType<LayerA>().Single();

            Calls.Reset();
            Gates.Arm("LayerA.Transition", "LayerN.Hide");
            var switchTo = main.SwitchTo<ScreenB>().Track();
            var b = main.Current;
            CollectionAssert.AreEquivalent(
                new[] { "ScreenA.Hide", "ScreenB.Show", "LayerN.Hide", "LayerA.Transition", "LayerB.Show" },
                Calls.Names);
            // The transitional layer moved to the new screen.
            Assert.AreSame(layerA, b.Layers.OfType<LayerA>().Single());
            Assert.AreSame(b, layerA.Screen);

            yield return Frames();
            Gates.Release("LayerA.Transition");
            yield return Frames();
            Assert.IsFalse(switchTo.IsCompleted, "LayerN is still hiding.");
            // The hidden layer is released only when the operation ends.
            Assert.AreEqual(0, Provider.Released);

            Gates.Release("LayerN.Hide");
            yield return WaitFor(switchTo);
            Assert.AreSame(b, Result(switchTo));
            Assert.AreEqual(1, Provider.Released);
            Assert.IsNull(a.Group);
            Assert.AreEqual(ScreenStatus.InHistory, a.Status);
        }

        [UnityTest]
        public IEnumerator Hide_FinishesWhenHideCallbacksFinish()
        {
            var main = Manager.AddSlot();
            var show = main.SwitchTo<ScreenA>().Track();
            yield return WaitFor(show);
            var screen = Result(show);

            Calls.Reset();
            Gates.Arm("ScreenA.Hide", "LayerA.Hide");
            var hide = main.Hide().Track();
            Assert.IsNull(main.Current);
            Assert.IsFalse(main.IsIdle, "The slot is busy until the screen is hidden.");
            CollectionAssert.AreEquivalent(new[] { "ScreenA.Hide", "LayerA.Hide", "LayerN.Hide" }, Calls.Names);

            yield return Frames();
            Gates.Release("ScreenA.Hide");
            yield return Frames();
            Assert.IsFalse(hide.IsCompleted, "LayerA is still hiding.");
            Assert.AreEqual(0, Provider.Released);

            Gates.Release("LayerA.Hide");
            yield return WaitFor(hide);
            AssertSucceeded(hide);
            Assert.IsTrue(main.IsIdle);
            Assert.AreEqual(ScreenStatus.InHistory, screen.Status);
            Assert.AreEqual(Provider.Created, Provider.Released);

            // Hiding an empty slot does nothing.
            var again = main.Hide().Track();
            yield return WaitFor(again);
            AssertSucceeded(again);
        }

        [UnityTest]
        public IEnumerator OnlyOneOperationAtATime_RejectedOperationsKeepHistory()
        {
            var main = Manager.AddSlot();
            var first = main.SwitchTo<ScreenA>().Track();
            yield return WaitFor(first);
            var a = Result(first);

            Gates.Arm("ScreenB.Show");
            var show = main.SwitchTo<ScreenB>().Track();
            AssertFailed<InvalidOperationException>(main.SwitchTo<ScreenC>().Track());
            AssertFailed<InvalidOperationException>(main.Hide().Track());
            AssertFailed<InvalidOperationException>(main.Back().Track());
            Assert.IsInstanceOf<ScreenB>(main.Current);

            Gates.Release("ScreenB.Show");
            yield return WaitFor(show);
            AssertSucceeded(show);
            Assert.IsTrue(main.CanGoBack);
            var back = main.Back().Track();
            yield return WaitFor(back);
            Assert.AreSame(a, Result(back));
            Assert.IsFalse(main.CanGoBack);
        }

        [UnityTest]
        public IEnumerator History()
        {
            var main = Manager.AddSlot();
            var a = main.SwitchTo<ScreenA>().Track();
            yield return WaitFor(a);
            var c = main.SwitchTo<ScreenC>(excludeFromHistory: true).Track();
            yield return WaitFor(c);
            var b = main.SwitchTo<ScreenB>().Track();
            yield return WaitFor(b);
            AssertSucceeded(b);
            Assert.IsTrue(main.CanGoBack);

            // ScreenC is excluded from the history, so Back goes to ScreenA.
            Gates.Arm("ScreenA.Show");
            var back = main.Back().Track();
            Assert.AreSame(Result(a), main.Current);
            Assert.IsFalse(main.CanGoBack);
            yield return Frames();
            Assert.IsFalse(back.IsCompleted, "Back waits for the callbacks too.");
            Gates.Release("ScreenA.Show");
            yield return WaitFor(back);
            Assert.AreSame(Result(a), Result(back));

            // With an empty history Back does nothing and returns null.
            var empty = main.Back().Track();
            yield return WaitFor(empty);
            Assert.IsNull(Result(empty));
            Assert.AreSame(Result(a), main.Current);

            // Showing the screen at the top of the history pops it instead of adding the current screen.
            var b2 = main.SwitchTo<ScreenB>().Track();
            yield return WaitFor(b2);
            Assert.IsTrue(main.CanGoBack);
            var a2 = main.SwitchTo<ScreenA>().Track();
            yield return WaitFor(a2);
            AssertSucceeded(a2);
            Assert.IsFalse(main.CanGoBack);

            // Hide adds the current screen to the history.
            var hide = main.Hide().Track();
            yield return WaitFor(hide);
            AssertSucceeded(hide);
            Assert.IsTrue(main.IsEmpty);
            Assert.IsTrue(main.CanGoBack);
            var backAfterHide = main.Back().Track();
            yield return WaitFor(backAfterHide);
            Assert.AreSame(Result(a2), Result(backAfterHide));
            Assert.IsFalse(main.CanGoBack);
        }

        [UnityTest]
        public IEnumerator Back_RecomposesScreenWithItsArgs()
        {
            var main = Manager.AddSlot();
            var first = main.SwitchTo<ArgScreen, string>("one").Track();
            yield return WaitFor(first);
            var second = main.SwitchTo<ArgScreen, string>("two").Track();
            yield return WaitFor(second);
            AssertSucceeded(second);
            Assert.IsEmpty(Result(first).Layers);

            Calls.Reset();
            var back = main.Back().Track();
            yield return WaitFor(back);
            Assert.AreSame(Result(first), Result(back));
            Assert.AreSame(main, Result(first).Group);
            Assert.AreEqual("one", Result(first).Value);
            // The screen is composed again with its arguments, and its layers receive them.
            CollectionAssert.AreEquivalent(
                new[]
                {
                    "ArgScreen.Hide(two)", "ArgScreen.Show(one)", "ArgLayerN.Hide(two)", "ArgLayer.Transition(one)",
                    "ArgLayerN.Show(one)"
                },
                Calls.Names);
            Assert.AreEqual("one", Result(first).Layers.OfType<ArgLayer>().Single().Args);
            Assert.IsFalse(main.CanGoBack);
        }

        [UnityTest]
        public IEnumerator SameScreenIsNoOp_ScreensComparedByTypeAndArgs()
        {
            var main = Manager.AddSlot();
            var first = main.SwitchTo<ArgScreen, string>("one").Track();
            yield return WaitFor(first);

            Calls.Reset();
            var same = main.SwitchTo<ArgScreen, string>("one").Track();
            yield return WaitFor(same);
            Assert.AreSame(Result(first), Result(same));
            Assert.IsEmpty(Calls.All);
            Assert.IsFalse(main.CanGoBack);

            var second = main.SwitchTo<ArgScreen, string>("two").Track();
            yield return WaitFor(second);
            Assert.AreNotSame(Result(first), Result(second));
            Assert.AreSame(Result(second), main.Current);
            Assert.IsTrue(main.CanGoBack);

            // A screen with arguments can't be shown without them.
            AssertFailed<InvalidOperationException>(main.SwitchTo<ArgScreen>().Track());

            var back = main.Back().Track();
            yield return WaitFor(back);
            Assert.AreSame(Result(first), Result(back));
        }
    }
}
