// Generated from Tests/Runtime/Async/Tasks/AsyncScreenStatusTests.cs by Tools/sync-flavours.sh.
// Edit that file and rerun the script instead of this one.

using System;
using System.Collections;
using System.Linq;
using System.Threading;
using NUnit.Framework;
using Rayleigh.Sklo.Async.Awaitables;
using Rayleigh.Sklo.ScreenGroups;
using Rayleigh.Sklo.Screens;
using UnityEngine.TestTools;

namespace Rayleigh.Sklo.Tests.Async.Awaitables
{
    public sealed class AsyncScreenStatusTests : AsyncTestBase
    {
        [SetUp]
        public void ResetStatusLog() => StatusLog.Reset();

        [TearDown]
        public void ClearStatusLog() => StatusLog.Reset();

        [UnityTest]
        public IEnumerator Status_IsShowingAndHidingWhileCallbacksAwait()
        {
            foreach (var group in new IScreenGroup[] { Manager.AddSlot(), Manager.AddStack(), Manager.AddSet() })
            {
                var name = group.GetType().Name;
                StatusLog.Reset();
                Gates.Arm("StatusScreenA.Show");
                var show = Show(group);
                var screen = (AsyncScreen)group.Screens[0];
                yield return Frames();
                Assert.IsFalse(show.IsCompleted, name);
                Assert.AreEqual(ScreenStatus.Showing, screen.Status, name);
                Assert.IsTrue(screen.IsActive, name);
                Assert.Throws<InvalidOperationException>(() => screen.Hide(), name);

                Gates.Release("StatusScreenA.Show");
                yield return WaitFor(show);
                Assert.AreSame(screen, Result(show), name);
                Assert.AreEqual(ScreenStatus.Shown, screen.Status, name);

                Gates.Arm("StatusScreenA.Hide");
                var hide = screen.Hide().Track();
                yield return Frames();
                Assert.IsFalse(hide.IsCompleted, name);
                Assert.AreEqual(ScreenStatus.Hiding, screen.Status, name);
                Assert.Throws<InvalidOperationException>(() => screen.Hide(), name);

                Gates.Release("StatusScreenA.Hide");
                yield return WaitFor(hide);
                AssertSucceeded(hide);
                var hidden = group is ISlotGroup ? ScreenStatus.InHistory : ScreenStatus.Discarded;
                Assert.AreEqual(hidden, screen.Status, name);
                CollectionAssert.AreEqual(new[]
                {
                    "StatusScreenA:Created>Showing",
                    "StatusScreenA:Showing>Shown",
                    "StatusScreenA:Shown>Hiding",
                    $"StatusScreenA:Hiding>{hidden}"
                }, StatusLog.Names, name);
            }
        }

        [UnityTest]
        public IEnumerator SetHide_ThrowsWhileScreenIsShowing()
        {
            var overlays = Manager.AddSet();
            var a = overlays.Show<StatusScreenA>().Track();
            var b = overlays.Show<StatusScreenB>().Track();
            yield return WaitFor(() => a.IsCompleted && b.IsCompleted);
            Gates.Arm("StatusScreenC.Show");
            var c = overlays.Show<StatusScreenC>().Track();
            var screenC = overlays.Screens[2];

            var hideAll = overlays.HideAll().Track();
            var hideC = overlays.Hide(screenC).Track();
            yield return WaitFor(() => hideAll.IsCompleted && hideC.IsCompleted);

            AssertFailed<InvalidOperationException>(hideAll);
            AssertFailed<InvalidOperationException>(hideC);
            // The other screens are not hidden and keep their layers.
            foreach (var screen in new AsyncScreen[] { Result(a), Result(b) })
            {
                Assert.AreEqual(ScreenStatus.Shown, screen.Status);
                Assert.AreEqual(1, screen.Layers.Count());
                Assert.AreSame(overlays, screen.Group);
            }

            Gates.Release("StatusScreenC.Show");
            yield return WaitFor(c);
            Assert.AreSame(screenC, Result(c));
            Assert.AreEqual(ScreenStatus.Shown, screenC.Status);

            var hideAllShown = overlays.HideAll().Track();
            yield return WaitFor(hideAllShown);
            AssertSucceeded(hideAllShown);
            Assert.IsTrue(overlays.IsIdle);
            Assert.IsTrue(new AsyncScreen[] { Result(a), Result(b), screenC }
                .All(screen => screen.Status == ScreenStatus.Discarded));
        }

        [UnityTest]
        public IEnumerator Destroy_DiscardsHistoryAndRethrowsHandlerException()
        {
            var main = Manager.AddSlot();
            var a = main.SwitchTo<StatusScreenA>().Track();
            yield return WaitFor(a);
            var b = main.SwitchTo<StatusScreenB>().Track();
            yield return WaitFor(b);
            Assert.AreEqual(ScreenStatus.InHistory, Result(a).Status);
            StatusLog.Handler = change =>
            {
                if (change.Previous == ScreenStatus.InHistory)
                    throw new InvalidOperationException("handler failed");
            };

            var destroy = main.DestroyAsync().Track();
            yield return WaitFor(destroy);

            AssertFailed<InvalidOperationException>(destroy);
            Assert.AreEqual("handler failed", destroy.Exception.Message);
            CollectionAssert.DoesNotContain(Manager.Groups, main);
            Assert.AreEqual(ScreenStatus.Discarded, Result(a).Status);
            Assert.AreEqual(ScreenStatus.Discarded, Result(b).Status);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator StatusHandlerException_TakesPriorityOverCancellation()
        {
            var main = Manager.AddSlot();
            Gates.ThrowOnCancel = true;
            Gates.ArmAll();
            StatusLog.Handler = change =>
            {
                if (change.Current == ScreenStatus.Shown)
                    throw new InvalidOperationException("handler failed");
            };
            using var source = new CancellationTokenSource();

            var show = main.SwitchTo<StatusScreenA>(cancellationToken: source.Token).Track();
            yield return Frames();
            Assert.IsFalse(show.IsCompleted);
            source.Cancel();
            yield return WaitFor(show);

            AssertFailed<InvalidOperationException>(show);
            Assert.AreEqual("handler failed", show.Exception.Message);
            Assert.AreEqual(ScreenStatus.Shown, main.Current.Status);
            LogAssert.NoUnexpectedReceived();
        }

        private static Op<StatusScreenA> Show(IScreenGroup group) => group switch
        {
            AsyncSlotGroup<AsyncScreen> slot => slot.SwitchTo<StatusScreenA>().Track(),
            AsyncStackGroup<AsyncScreen> stack => stack.Push<StatusScreenA>().Track(),
            AsyncSetGroup<AsyncScreen> set => set.Show<StatusScreenA>().Track(),
            _ => throw new ArgumentOutOfRangeException(nameof(group))
        };
    }
}
