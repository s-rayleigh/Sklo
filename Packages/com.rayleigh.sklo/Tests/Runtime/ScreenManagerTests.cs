using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rayleigh.Sklo.ScreenGroups;
using Rayleigh.Sklo.ScreenManagers;
using Rayleigh.Sklo.Screens;
using UnityEngine;

namespace Rayleigh.Sklo.Tests
{
    public sealed class ScreenManagerTests : ScreenGroupTestBase
    {
        [Test]
        public void Blocking()
        {
            var (main, modals, overlays) = Manager.AddDefaultGroups();
            main.SwitchTo<ScreenN>();
            modals.Push<ScreenN>();
            Assert.IsTrue(main.IsBlocked);
            Assert.Throws<InvalidOperationException>(() => main.SwitchTo<OtherN>());
            Assert.Throws<InvalidOperationException>(() => main.Hide());
            overlays.Show<ScreenN>();
            modals.Pop();
            Assert.IsFalse(main.IsBlocked);
            main.SwitchTo<OtherN>();

            // Destroy ignores blocking and unregisters.
            modals.Push<ScreenN>();
            main.Destroy();
            Assert.IsTrue(main.IsEmpty);
            Assert.IsFalse(Manager.Groups.Contains(main));
            modals.Destroy();
            Assert.AreEqual(1, Manager.Groups.Count);
        }

        [Test]
        public void GroupOrdering()
        {
            var a = Manager.AddSlot();
            var b = Manager.AddSlot();
            var first = Manager.AddSlot(GroupOrderingOptions.First());
            var beforeB = Manager.AddSlot(GroupOrderingOptions.Before(b));
            var afterA = Manager.AddSlot(GroupOrderingOptions.After(a));
            CollectionAssert.AreEqual(new IScreenGroup[] { first, a, afterA, beforeB, b }, Manager.Groups);
            var indices = Manager.Groups.Select(g => ((BaseScreenGroup)g).Screens.Count).ToArray();
            Assert.AreEqual(5, indices.Length);

            first.SwitchTo<ScreenN>();
            a.SwitchTo<ScreenN>();
            afterA.SwitchTo<ScreenN>();
            beforeB.SwitchTo<ScreenN>();
            b.SwitchTo<ScreenN>();
            var siblings = Manager.DisplayedScreens.Select(s => s.ParentContainer.GetSiblingIndex()).ToArray();
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4 }, siblings);

            var other = new ScreenManager(Provider, (RectTransform)Root.transform);
            Assert.Throws<ArgumentException>(() => Manager.AddSlot(GroupOrderingOptions.Before(other.AddSlot())));
        }

        [Test]
        public void Destroy_DetachesQueuesAndRaisesManagerEvents()
        {
            var modals = Manager.AddStack();
            var queue = Manager.AddQueue(modals);
            var events = new List<string>();
            Manager.AfterScreenHide += (s, g) => events.Add($"{s.GetType().Name}:{g == modals}");
            modals.Push<ScreenN>();
            queue.Enqueue<OtherN>();
            modals.Destroy();
            CollectionAssert.AreEqual(new[] { "ScreenN:True" }, events);
            Assert.Throws<InvalidOperationException>(() => queue.Enqueue<OtherN>());
            Assert.Throws<InvalidOperationException>(() => modals.Push<ScreenN>());
            Assert.AreEqual(Provider.Created, Provider.Released);
        }

        [Test]
        public void NestedOperationInOtherGroupFromCallback()
        {
            var (main, modals, overlays) = Manager.AddDefaultGroups();
            main.AfterScreenShow += s =>
            {
                if (s is ScreenN)
                    overlays.Show<OtherN>();
            };
            main.SwitchTo<ScreenN>();
            Assert.AreEqual(1, overlays.Screens.Count);
        }

        [Test]
        public void NestedOperationInSameGroupFromAfterEvent()
        {
            var main = Manager.AddSlot();
            ScreenAB nested = null;
            // The screen "after" events are raised once the operation has ended, so the group is not busy.
            main.AfterScreenShow += s =>
            {
                if (s is ScreenN)
                    nested = main.SwitchTo<ScreenAB>();
            };
            var first = main.SwitchTo<ScreenN>();
            Assert.IsNotNull(nested);
            Assert.AreSame(nested, main.Current);
            Assert.AreEqual(ScreenStatus.InHistory, first.Status);
            Assert.IsFalse(main.IsBusy);
        }
    }
}
