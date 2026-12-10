// Generated from Tests/Runtime/Async/Tasks/AsyncSetGroupTests.cs by Tools/sync-flavours.sh.
// Edit that file and rerun the script instead of this one.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rayleigh.Sklo.ScreenGroups;
using Rayleigh.Sklo.Screens;
using UnityEngine.TestTools;

namespace Rayleigh.Sklo.Tests.Async.Awaitables
{
    public sealed class AsyncSetGroupTests : AsyncTestBase
    {
        [UnityTest]
        public IEnumerator Show_FinishesWhenCallbacksFinish()
        {
            var overlays = Manager.AddSet();
            var events = RecordEvents(overlays);
            var managerEvents = new List<IScreenGroup>();
            Manager.AfterScreenShow += (_, group) => managerEvents.Add(group);
            Gates.Arm("ScreenA.Show");

            var show = overlays.Show<ScreenA>().Track();
            Assert.AreEqual(1, overlays.Screens.Count);
            Assert.IsTrue(overlays.IsBusy);
            yield return Frames();
            Assert.IsFalse(show.IsCompleted);
            Assert.IsEmpty(events);
            Assert.IsEmpty(managerEvents);

            Gates.Release("ScreenA.Show");
            yield return WaitFor(show);
            Assert.AreSame(overlays.Screens[0], Result(show));
            Assert.IsFalse(overlays.IsBusy);
            CollectionAssert.AreEqual(new[] { "ScreenA.AfterShow" }, events);
            CollectionAssert.AreEqual(new[] { overlays }, managerEvents);
        }

        [UnityTest]
        public IEnumerator OperationsRunConcurrently()
        {
            var overlays = Manager.AddSet();
            Gates.Arm("ScreenA.Show");
            var a = overlays.Show<ScreenA>().Track();
            var screenA = overlays.Screens[0];

            // Other screens are shown and hidden while ScreenA is still showing.
            var b = overlays.Show<ScreenB>().Track();
            yield return WaitFor(b);
            AssertSucceeded(b);
            Gates.Arm("ScreenB.Hide");
            var hideB = overlays.Hide(Result(b)).Track();
            var c = overlays.Show<ScreenC>().Track();
            yield return WaitFor(c);
            CollectionAssert.AreEqual(new BaseScreen[] { screenA, Result(c) }, overlays.Screens);

            Gates.Release("ScreenB.Hide");
            yield return WaitFor(hideB);
            AssertSucceeded(hideB);
            Assert.IsFalse(a.IsCompleted);
            Assert.IsTrue(overlays.IsBusy);

            Gates.Release("ScreenA.Show");
            yield return WaitFor(a);
            Assert.AreSame(screenA, Result(a));
            Assert.IsFalse(overlays.IsBusy);
        }

        [UnityTest]
        public IEnumerator ComparerOrdersScreens()
        {
            var overlays = Manager.AddSet<PriorityScreen>(
                Comparer<PriorityScreen>.Create((x, y) => x.Priority.CompareTo(y.Priority)));
            var p2 = overlays.Show<P2>().Track();
            yield return WaitFor(p2);
            var p1 = overlays.Show<P1>().Track();
            yield return WaitFor(p1);
            var p3 = overlays.Show<P3>().Track();
            yield return WaitFor(p3);
            var p2B = overlays.Show<P2>().Track();
            yield return WaitFor(p2B);

            // Screens that compare equal keep insertion order.
            var expected = new PriorityScreen[] { Result(p1), Result(p2), Result(p2B), Result(p3) };
            CollectionAssert.AreEqual(expected, overlays.Screens);
            var order = expected.Select(s => s.ParentContainer.GetSiblingIndex()).ToArray();
            CollectionAssert.IsOrdered(order);

            var hide = overlays.Hide(Result(p2)).Track();
            yield return WaitFor(hide);
            AssertSucceeded(hide);
            CollectionAssert.AreEqual(new PriorityScreen[] { Result(p1), Result(p2B), Result(p3) }, overlays.Screens);
        }

        [UnityTest]
        public IEnumerator HideAll_HidesTopDown_ScreensHideThemselves()
        {
            var overlays = Manager.AddSet();
            var a = overlays.Show<ScreenA>().Track();
            yield return WaitFor(a);
            var b = overlays.Show<ScreenB>().Track();
            yield return WaitFor(b);
            var c = overlays.Show<ScreenC>().Track();
            yield return WaitFor(c);

            // A screen hides itself from its set.
            Gates.Arm("ScreenB.Hide");
            var hideB = Result(b).Hide().Track();
            CollectionAssert.AreEqual(new BaseScreen[] { Result(a), Result(c) }, overlays.Screens);

            var events = RecordEvents(overlays);
            Gates.Arm("ScreenA.Hide");
            var hideAll = overlays.HideAll().Track();
            Assert.IsTrue(overlays.IsEmpty);
            yield return Frames();
            Assert.IsFalse(hideAll.IsCompleted);
            Gates.Release("ScreenA.Hide");
            yield return WaitFor(hideAll);
            AssertSucceeded(hideAll);
            CollectionAssert.AreEqual(new[] { "ScreenC.AfterHide", "ScreenA.AfterHide" }, events);

            // HideAll doesn't wait for other operations.
            Assert.IsFalse(hideB.IsCompleted);
            Assert.IsFalse(overlays.IsIdle);
            Gates.Release("ScreenB.Hide");
            yield return WaitFor(hideB);
            AssertSucceeded(hideB);
            Assert.IsTrue(overlays.IsIdle);
            Assert.AreEqual(Provider.Created, Provider.Released);

            AssertFailed<InvalidOperationException>(overlays.Hide(Result(b)).Track());
        }
    }
}
