using System;
using System.Collections.Generic;
using NUnit.Framework;
using Rayleigh.Sklo.ScreenManagers;

namespace Rayleigh.Sklo.Tests
{
    public sealed class ScreenQueueTests : ScreenGroupTestBase
    {
        [Test]
        public void ShowsWhenReady_ByPriority()
        {
            var (main, modals, _) = Manager.AddDefaultGroups();
            var queue = Manager.AddQueue(modals);
            var shown = new List<string>();
            modals.AfterScreenShow += s => shown.Add(s.GetType().Name);

            queue.Enqueue<P1>();
            Assert.IsInstanceOf<P1>(modals.Top);
            queue.Enqueue<P2>(priority: 1);
            queue.Enqueue<P3>(priority: 5);
            queue.Enqueue<ScreenN>(priority: 5);
            Assert.AreEqual(1, modals.Screens.Count);

            modals.Pop();
            Assert.IsInstanceOf<P3>(modals.Top);
            modals.Pop();
            Assert.IsInstanceOf<ScreenN>(modals.Top);
            modals.Pop();
            Assert.IsInstanceOf<P2>(modals.Top);
            modals.Pop();
            Assert.IsTrue(modals.IsEmpty);
            CollectionAssert.AreEqual(new[] { "P1", "P3", "ScreenN", "P2" }, shown);

            // A queue on a blocked group waits until the blocker is idle.
            var mainQueue = Manager.AddQueue(main);
            modals.Push<ScreenN>();
            mainQueue.Enqueue<OtherN>();
            Assert.IsTrue(main.IsEmpty);
            modals.Pop();
            Assert.IsInstanceOf<OtherN>(main.Current);
        }

        [Test]
        public void ShowFailed()
        {
            var modals = Manager.AddStack();
            var queue = Manager.AddQueue(modals);
            var failures = new List<Exception>();
            queue.ShowFailed += (_, e) => failures.Add(e);
            queue.Enqueue<FailingScreen>();
            Assert.AreEqual(1, failures.Count);
            Assert.IsTrue(modals.IsIdle);
            // The layer created before the failure was released.
            Assert.AreEqual(Provider.Created, Provider.Released);
            queue.Enqueue<ScreenN>();
            Assert.IsInstanceOf<ScreenN>(modals.Top);
            Assert.Throws<InvalidOperationException>(() => queue.Enqueue<ArgScreen>());
        }
    }
}
