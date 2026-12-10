// Generated from Tests/Runtime/Async/Tasks/AsyncArgsTests.cs by Tools/sync-flavours.sh.
// Edit that file and rerun the script instead of this one.

using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Rayleigh.Sklo.Tests.Async.Awaitables
{
    /// <summary>
    /// Arguments of screens and layers are available in their OnShow, OnHide and OnTransition.
    /// </summary>
    /// <remarks>
    /// <see cref="ArgScreen"/> passes its arguments to a transitional and a non-transitional layer.
    /// Calls are recorded with the arguments the screen or layer had when the callback started.
    /// </remarks>
    public sealed class AsyncArgsTests : AsyncTestBase
    {
        [UnityTest]
        public IEnumerator Slot()
        {
            var main = Manager.AddSlot();
            var first = main.SwitchTo<ArgScreen, string>("one").Track();
            yield return WaitFor(first);
            AssertSucceeded(first);
            CollectionAssert.AreEquivalent(
                new[] { "ArgScreen.Show(one)", "ArgLayer.Show(one)", "ArgLayerN.Show(one)" }, Calls.Names);

            // The transitional layer receives the arguments of the new screen before its transition.
            // The non-transitional layer of the old screen hides with the old arguments.
            Calls.Reset();
            var second = main.SwitchTo<ArgScreen, string>("two").Track();
            yield return WaitFor(second);
            AssertSucceeded(second);
            CollectionAssert.AreEquivalent(
                new[]
                {
                    "ArgScreen.Hide(one)", "ArgScreen.Show(two)", "ArgLayerN.Hide(one)", "ArgLayer.Transition(two)",
                    "ArgLayerN.Show(two)"
                },
                Calls.Names);

            Calls.Reset();
            var hide = main.Hide().Track();
            yield return WaitFor(hide);
            AssertSucceeded(hide);
            CollectionAssert.AreEquivalent(
                new[] { "ArgScreen.Hide(two)", "ArgLayer.Hide(two)", "ArgLayerN.Hide(two)" }, Calls.Names);
        }

        [UnityTest]
        public IEnumerator Stack()
        {
            var modals = Manager.AddStack();
            var first = modals.Push<ArgScreen, string>("one").Track();
            yield return WaitFor(first);
            AssertSucceeded(first);

            Calls.Reset();
            var second = modals.Push<ArgScreen, string>("two").Track();
            yield return WaitFor(second);
            AssertSucceeded(second);
            CollectionAssert.AreEquivalent(
                new[] { "ArgScreen.Show(two)", "ArgLayer.Show(two)", "ArgLayerN.Show(two)" }, Calls.Names);

            Calls.Reset();
            var replace = modals.Replace<ArgScreen, string>("three").Track();
            yield return WaitFor(replace);
            AssertSucceeded(replace);
            CollectionAssert.AreEquivalent(
                new[]
                {
                    "ArgScreen.Hide(two)", "ArgScreen.Show(three)", "ArgLayerN.Hide(two)",
                    "ArgLayer.Transition(three)", "ArgLayerN.Show(three)"
                },
                Calls.Names);

            Calls.Reset();
            var pop = modals.Pop().Track();
            yield return WaitFor(pop);
            AssertSucceeded(pop);
            CollectionAssert.AreEquivalent(
                new[] { "ArgScreen.Hide(three)", "ArgLayer.Hide(three)", "ArgLayerN.Hide(three)" }, Calls.Names);

            // The screen below kept its arguments.
            Calls.Reset();
            var pop2 = modals.Pop().Track();
            yield return WaitFor(pop2);
            AssertSucceeded(pop2);
            CollectionAssert.AreEquivalent(
                new[] { "ArgScreen.Hide(one)", "ArgLayer.Hide(one)", "ArgLayerN.Hide(one)" }, Calls.Names);
        }

        [UnityTest]
        public IEnumerator Set()
        {
            var overlays = Manager.AddSet();
            var first = overlays.Show<ArgScreen, string>("one").Track();
            yield return WaitFor(first);
            var second = overlays.Show<ArgScreen, string>("two").Track();
            yield return WaitFor(second);
            AssertSucceeded(second);
            CollectionAssert.AreEquivalent(
                new[]
                {
                    "ArgScreen.Show(one)", "ArgLayer.Show(one)", "ArgLayerN.Show(one)",
                    "ArgScreen.Show(two)", "ArgLayer.Show(two)", "ArgLayerN.Show(two)"
                },
                Calls.Names);
            Assert.AreEqual("one", Result(first).Layers.OfType<ArgLayer>().Single().Args);

            Calls.Reset();
            var hide = overlays.Hide(Result(first)).Track();
            yield return WaitFor(hide);
            AssertSucceeded(hide);
            CollectionAssert.AreEquivalent(
                new[] { "ArgScreen.Hide(one)", "ArgLayer.Hide(one)", "ArgLayerN.Hide(one)" }, Calls.Names);

            Calls.Reset();
            var hideAll = overlays.HideAll().Track();
            yield return WaitFor(hideAll);
            AssertSucceeded(hideAll);
            CollectionAssert.AreEquivalent(
                new[] { "ArgScreen.Hide(two)", "ArgLayer.Hide(two)", "ArgLayerN.Hide(two)" }, Calls.Names);
        }

        [UnityTest]
        public IEnumerator ArgsStayAvailableWhileCallbacksAreHeld()
        {
            var main = Manager.AddSlot();
            var first = main.SwitchTo<ArgScreen, string>("one").Track();
            yield return WaitFor(first);
            var layer = Result(first).Layers.OfType<ArgLayer>().Single();

            Gates.Arm("ArgLayer.Transition");
            var second = main.SwitchTo<ArgScreen, string>("two").Track();
            Assert.AreEqual("two", layer.Args);
            yield return Frames();
            Assert.AreEqual("two", layer.Args);
            Assert.AreEqual("one", Result(first).Value);

            Gates.Release("ArgLayer.Transition");
            yield return WaitFor(second);
            Assert.AreEqual("two", Result(second).Value);
            Assert.AreEqual("two", layer.Args);
        }
    }
}
