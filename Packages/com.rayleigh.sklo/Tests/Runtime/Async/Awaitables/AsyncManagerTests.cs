// Generated from Tests/Runtime/Async/Tasks/AsyncManagerTests.cs by Tools/sync-flavours.sh.
// Edit that file and rerun the script instead of this one.

using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using Rayleigh.Sklo.Async.Awaitables;
using Rayleigh.Sklo.ScreenGroups;
using UnityEngine.TestTools;

namespace Rayleigh.Sklo.Tests.Async.Awaitables
{
    /// <summary>
    /// Creating, ordering and destroying groups.
    /// </summary>
    public sealed class AsyncManagerTests : AsyncTestBase
    {
        [UnityTest]
        public IEnumerator GroupsAreOrderedAndUseTheirOwnProvider()
        {
            var (main, modals, overlays) = Manager.AddDefaultGroups();
            var hudProvider = new TestProvider();
            var hud = Manager.AddSet(ordering: GroupOrderingOptions.Before(modals), layerViewProvider: hudProvider);
            var background = Manager.AddSlot(ordering: GroupOrderingOptions.First());
            CollectionAssert.AreEqual(new IScreenGroup[] { background, main, hud, modals, overlays }, Manager.Groups);

            var shows = new Op[]
            {
                background.SwitchTo<ScreenA>().Track(), main.SwitchTo<ScreenA>().Track(),
                hud.Show<ScreenA>().Track(), overlays.Show<ScreenA>().Track()
            };
            foreach (var show in shows)
            {
                yield return WaitFor(show);
                AssertSucceeded(show);
            }

            CollectionAssert.AreEqual(new[] { 0, 1, 2, 4 },
                new[] { background.Current, main.Current, hud.Screens[0], overlays.Screens[0] }.Select(GroupIndex));
            Assert.AreEqual(2, hudProvider.Created);
            Assert.AreEqual(6, Provider.Created);
        }

        [UnityTest]
        public IEnumerator Destroy_DetachesQueues_UnblocksGroups()
        {
            var (main, modals, _) = Manager.AddDefaultGroups();
            var queue = Manager.AddQueue(modals);
            queue.Enqueue<ScreenA>();
            queue.Enqueue<ScreenB>();
            yield return WaitFor(() => !modals.IsBusy);
            Assert.IsTrue(main.IsBlocked);

            var destroy = modals.DestroyAsync().Track();
            yield return WaitFor(destroy);
            AssertSucceeded(destroy);
            // The queue was detached before the stack became idle, so ScreenB was not shown.
            CollectionAssert.DoesNotContain(Calls.Names, "ScreenB.Show");
            CollectionAssert.Contains(Calls.Names, "ScreenA.Hide");
            Assert.Throws<InvalidOperationException>(() => queue.Enqueue<ScreenC>());
            CollectionAssert.DoesNotContain(Manager.Groups, modals);
            Assert.IsFalse(main.IsBlocked);
            Assert.AreEqual(Provider.Created, Provider.Released);

            // A destroyed group can't be used.
            AssertFailed<InvalidOperationException>(modals.Push<ScreenA>().Track());
            AssertFailed<InvalidOperationException>(modals.DestroyAsync().Track());
        }

        [UnityTest]
        public IEnumerator Destroy_WaitsForOperationInProgress_IgnoresBlocking()
        {
            var main = Manager.AddSlot();
            var modals = Manager.AddStack(blocks: new[] { main });
            Gates.Arm("ScreenA.Show");
            var show = main.SwitchTo<ScreenA>().Track();
            var push = modals.Push<ScreenB>().Track();
            yield return WaitFor(push);
            AssertSucceeded(push);
            Assert.IsTrue(main.IsBlocked);

            Gates.Arm("ScreenA.Hide");
            var destroy = main.DestroyAsync().Track();
            yield return Frames();
            CollectionAssert.DoesNotContain(Calls.Names, "ScreenA.Hide", "Hiding starts after the show.");

            Gates.Release("ScreenA.Show");
            yield return WaitFor(show);
            AssertSucceeded(show);
            yield return WaitFor(() => Calls.All.Exists(call => call.Name == "ScreenA.Hide"));
            Assert.IsFalse(destroy.IsCompleted);

            Gates.Release("ScreenA.Hide");
            yield return WaitFor(destroy);
            AssertSucceeded(destroy);
            CollectionAssert.DoesNotContain(Manager.Groups, main);
            Assert.AreEqual(1, Manager.Groups.Count);
            // Only the views of the modal are left.
            Assert.AreEqual(Provider.Created - 2, Provider.Released);
        }

        [UnityTest]
        public IEnumerator Dispose_DestroysAllGroups()
        {
            var (main, modals, overlays) = Manager.AddDefaultGroups();
            var show = overlays.Show<ScreenC>().Track();
            yield return WaitFor(show);
            AssertSucceeded(show);

            // Disposing cancels the callbacks of operations in progress.
            Gates.ArmAll();
            var mainShow = main.SwitchTo<ScreenA>().Track();
            var push = modals.Push<ScreenB>().Track();
            Manager.Dispose();
            yield return WaitFor(() => Manager.Groups.Count == 0);
            Assert.AreEqual(0, Manager.Groups.Count);
            yield return WaitFor(() => mainShow.IsCompleted && push.IsCompleted);
            AssertSucceeded(mainShow);
            AssertSucceeded(push);
            Assert.AreEqual(Provider.Created, Provider.Released);
            Assert.Throws<ObjectDisposedException>(() => Manager.AddSlot());
        }
    }
}
