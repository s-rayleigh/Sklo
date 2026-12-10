// Generated from Tests/Runtime/Async/Tasks/AsyncStackGroupTests.cs by Tools/sync-flavours.sh.
// Edit that file and rerun the script instead of this one.

using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Rayleigh.Sklo.Tests.Async.Awaitables
{
    public sealed class AsyncStackGroupTests : AsyncTestBase
    {
        [UnityTest]
        public IEnumerator Push_FinishesWhenCallbacksFinish_ScreensBelowGetNoCallbacks()
        {
            var modals = Manager.AddStack();
            var events = RecordEvents(modals);
            Gates.Arm("LayerA.Show");

            var push = modals.Push<ScreenA>().Track();
            Assert.IsInstanceOf<ScreenA>(modals.Top);
            Assert.IsTrue(modals.IsBusy);
            yield return Frames();
            Assert.IsFalse(push.IsCompleted);
            Assert.IsEmpty(events);

            Gates.Release("LayerA.Show");
            yield return WaitFor(push);
            var a = Result(push);
            Assert.AreSame(modals.Top, a);
            CollectionAssert.AreEqual(new[] { "ScreenA.AfterShow" }, events);

            Calls.Reset();
            var push2 = modals.Push<ScreenB>().Track();
            yield return WaitFor(push2);
            var b = Result(push2);
            CollectionAssert.AreEquivalent(new[] { "ScreenB.Show", "LayerA.Show", "LayerB.Show" }, Calls.Names);
            Assert.AreNotSame(a.ParentContainer, b.ParentContainer);
            Assert.Less(a.ParentContainer.GetSiblingIndex(), b.ParentContainer.GetSiblingIndex());
            // Layers are not shared between screens of a stack.
            Assert.AreEqual(4, Provider.Created);
        }

        [UnityTest]
        public IEnumerator Pop_FinishesWhenHideCallbacksFinish()
        {
            var modals = Manager.AddStack();
            var push = modals.Push<ScreenA>().Track();
            yield return WaitFor(push);
            var push2 = modals.Push<ScreenB>().Track();
            yield return WaitFor(push2);
            var b = Result(push2);
            var container = b.ParentContainer;

            Calls.Reset();
            Gates.Arm("LayerB.Hide");
            var pop = modals.Pop().Track();
            Assert.AreSame(Result(push), modals.Top);
            CollectionAssert.AreEquivalent(new[] { "ScreenB.Hide", "LayerA.Hide", "LayerB.Hide" }, Calls.Names);

            yield return Frames();
            Assert.IsFalse(pop.IsCompleted);
            Assert.IsFalse(container == null, "The container is kept while the screen is hiding.");
            Assert.AreEqual(0, Provider.Released);

            Gates.Release("LayerB.Hide");
            yield return WaitFor(pop);
            AssertSucceeded(pop);
            Assert.AreEqual(2, Provider.Released);
            Assert.IsNull(b.Group);
            // Destroy takes effect at the end of the frame.
            yield return null;
            Assert.IsTrue(container == null);
        }

        [UnityTest]
        public IEnumerator Replace_TransitionsLayersAndFinishesWhenCallbacksFinish()
        {
            var modals = Manager.AddStack();
            var push = modals.Push<ScreenA>().Track();
            yield return WaitFor(push);
            var a = Result(push);
            var container = a.ParentContainer;
            var layerA = a.Layers.OfType<LayerA>().Single();

            Calls.Reset();
            Gates.Arm("LayerA.Transition");
            var replace = modals.Replace<ScreenB>().Track();
            var b = modals.Top;
            Assert.IsInstanceOf<ScreenB>(b);
            Assert.AreSame(container, b.ParentContainer);
            Assert.AreSame(layerA, b.Layers.OfType<LayerA>().Single());
            CollectionAssert.AreEquivalent(
                new[] { "ScreenA.Hide", "ScreenB.Show", "LayerN.Hide", "LayerA.Transition", "LayerB.Show" },
                Calls.Names);

            yield return Frames();
            Assert.IsFalse(replace.IsCompleted);
            Gates.Release("LayerA.Transition");
            yield return WaitFor(replace);
            Assert.AreSame(b, Result(replace));
            Assert.AreEqual(1, modals.Screens.Count);
            Assert.AreEqual(1, Provider.Released);
            Assert.IsNull(a.Group);
        }

        [UnityTest]
        public IEnumerator HideAll_HidesTopDownAndFinishesWhenCallbacksFinish()
        {
            var modals = Manager.AddStack();
            var push = modals.Push<ScreenA>().Track();
            yield return WaitFor(push);
            var push2 = modals.Push<ScreenB>().Track();
            yield return WaitFor(push2);
            AssertSucceeded(push2);
            var events = RecordEvents(modals);

            Gates.Arm("ScreenA.Hide");
            var hideAll = modals.HideAll().Track();
            Assert.IsTrue(modals.IsEmpty);
            Assert.IsFalse(modals.IsIdle);
            yield return Frames();
            Assert.IsFalse(hideAll.IsCompleted);
            Assert.IsEmpty(events);

            Gates.Release("ScreenA.Hide");
            yield return WaitFor(hideAll);
            AssertSucceeded(hideAll);
            CollectionAssert.AreEqual(new[] { "ScreenB.AfterHide", "ScreenA.AfterHide" }, events);
            Assert.IsTrue(modals.IsIdle);
            Assert.AreEqual(Provider.Created, Provider.Released);

            // Hiding all screens of an empty stack does nothing.
            var again = modals.HideAll().Track();
            yield return WaitFor(again);
            AssertSucceeded(again);
        }

        [UnityTest]
        public IEnumerator OnlyTopScreenCanBeHidden_OneOperationAtATime()
        {
            var modals = Manager.AddStack();
            var push = modals.Push<ScreenA>().Track();
            yield return WaitFor(push);
            var a = Result(push);
            var push2 = modals.Push<ScreenB>().Track();
            yield return WaitFor(push2);
            var b = Result(push2);

            Assert.Throws<InvalidOperationException>(() => a.Hide());

            // A screen hides itself from its stack by popping.
            Gates.Arm("ScreenB.Hide");
            var hide = b.Hide().Track();
            Assert.AreSame(a, modals.Top);
            AssertFailed<InvalidOperationException>(modals.Push<ScreenC>().Track());
            AssertFailed<InvalidOperationException>(modals.Pop().Track());
            AssertFailed<InvalidOperationException>(modals.Replace<ScreenC>().Track());
            AssertFailed<InvalidOperationException>(modals.HideAll().Track());

            Gates.Release("ScreenB.Hide");
            yield return WaitFor(hide);
            AssertSucceeded(hide);
            Assert.AreEqual(1, modals.Screens.Count);

            var pop = modals.Pop().Track();
            yield return WaitFor(pop);
            AssertSucceeded(pop);
            AssertFailed<InvalidOperationException>(modals.Pop().Track());
            AssertFailed<InvalidOperationException>(modals.Replace<ScreenC>().Track());
            Assert.Throws<InvalidOperationException>(() => a.Hide(), "The screen is not displayed.");
        }
    }
}
