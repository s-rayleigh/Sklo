using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Rayleigh.Sklo.Tests
{
    public sealed class StackGroupTests : ScreenGroupTestBase
    {
        [Test]
        public void PushPopReplace()
        {
            var modals = Manager.AddStack();
            var a = modals.Push<ScreenAB>();
            var b = modals.Push<ScreenN>();
            Assert.AreSame(b, modals.Top);
            Assert.AreEqual(2, modals.Screens.Count);
            Assert.AreNotSame(a.ParentContainer, b.ParentContainer);
            Assert.Less(a.ParentContainer.GetSiblingIndex(), b.ParentContainer.GetSiblingIndex());

            Assert.Throws<InvalidOperationException>(() => a.Hide());

            var bContainer = b.ParentContainer;
            var c = modals.Replace<ScreenAN>();
            Assert.AreSame(bContainer, c.ParentContainer);
            Assert.AreSame(c, modals.Top);

            Log.Entries.Clear();
            var d = modals.Replace<ScreenAB>();
            // LayerA transitions, LayerN hides, LayerB shows.
            CollectionAssert.AreEquivalent(new[] { "LayerN.Hide", "LayerA.Transition", "LayerB.Show" }, Log.Entries);

            d.Hide();
            Assert.AreSame(a, modals.Top);
            modals.Pop();
            Assert.IsTrue(modals.IsEmpty);
            Assert.Throws<InvalidOperationException>(() => modals.Pop());
        }

        [Test]
        public void HideAllTopDown()
        {
            var modals = Manager.AddStack();
            modals.Push<ScreenN>();
            modals.Push<OtherN>();
            var hidden = new List<string>();
            modals.AfterScreenHide += s => hidden.Add(s.GetType().Name);
            modals.HideAll();
            CollectionAssert.AreEqual(new[] { "OtherN", "ScreenN" }, hidden);
            Assert.IsTrue(modals.IsIdle);
        }
    }
}
