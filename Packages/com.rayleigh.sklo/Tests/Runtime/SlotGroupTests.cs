using System;
using System.Linq;
using NUnit.Framework;

namespace Rayleigh.Sklo.Tests
{
    public sealed class SlotGroupTests : ScreenGroupTestBase
    {
        [Test]
        public void TransitionalLayersAreReusedAndOrderedByNewScreen()
        {
            var main = Manager.AddSlot();
            var ab = main.SwitchTo<ScreenAB>();
            var layerA = ab.Layers.OfType<LayerA>().Single();
            var container = ab.ParentContainer;
            CollectionAssert.AreEqual(new[] { "ViewA", "ViewB" }, ViewOrder(container));

            Log.Entries.Clear();
            var ba = main.SwitchTo<ScreenBA>();
            Assert.AreSame(layerA, ba.Layers.OfType<LayerA>().Single());
            Assert.AreSame(ba, layerA.Screen);
            Assert.AreSame(main, ba.Group);
            Assert.IsNull(ab.Group);
            CollectionAssert.AreEqual(new[] { "ViewB", "ViewA" }, ViewOrder(container));
            CollectionAssert.AreEquivalent(new[] { "LayerA.Transition", "LayerB.Transition" }, Log.Entries);
            Assert.AreEqual(2, Provider.Created);
        }

        [Test]
        public void History()
        {
            var main = Manager.AddSlot();
            main.SwitchTo<ScreenN>();
            main.SwitchTo<OtherN>(excludeFromHistory: true);
            main.SwitchTo<ScreenAB>();
            Assert.IsTrue(main.CanGoBack);
            // OtherN is excluded, so back goes to ScreenN.
            Assert.IsInstanceOf<ScreenN>(main.Back());
            Assert.IsFalse(main.CanGoBack);
            Assert.IsNull(main.Back());

            // Showing the top of history pops it instead of adding the current one.
            main.SwitchTo<ScreenAB>();
            main.SwitchTo<ScreenN>();
            Assert.IsFalse(main.CanGoBack);

            // Hide keeps the screen in history.
            main.Hide();
            Assert.IsTrue(main.IsEmpty);
            Assert.IsInstanceOf<ScreenN>(main.Back());
            main.Hide();
            main.Hide();
        }

        [Test]
        public void BackRecomposesScreenWithItsArgs()
        {
            var main = Manager.AddSlot();
            var first = main.SwitchTo<SpecScreen, string>("T0:forest N0 N1");
            var container = first.ParentContainer;
            main.SwitchTo<SpecScreen, string>("T0:desert N2");
            Assert.IsEmpty(first.Layers);

            Assert.AreSame(first, main.Back());
            Assert.AreSame(first, main.Current);
            Assert.AreSame(main, first.Group);
            Assert.AreEqual("T0:forest N0 N1", first.Spec);
            CollectionAssert.AreEqual(new[] { "T0:forest", "N0", "N1" },
                first.Layers.Select(l => l.GetType().Name + (l.Key is null ? "" : ":" + l.Key)));
            Assert.IsTrue(first.Layers.All(l => l.Screen == first && l.View.Layer == l));
            CollectionAssert.AreEqual(new[] { "ViewT0:forest", "ViewN0", "ViewN1" }, ViewOrder(container));
            // Views of the hidden screen were released, so going back creates them again: 3 + 2 + 3.
            Assert.AreEqual(8, Provider.Created);
        }

        [Test]
        public void SameScreenIsNoOp_ArgsCompared()
        {
            var main = Manager.AddSlot();
            var first = main.SwitchTo<ArgScreen, int>(1);
            Assert.AreSame(first, main.SwitchTo<ArgScreen, int>(1));
            var second = main.SwitchTo<ArgScreen, int>(2);
            Assert.AreNotSame(first, second);
            Assert.AreSame(main.Current, second);
            Assert.Throws<InvalidOperationException>(() => main.SwitchTo<ArgScreen>());
            Assert.AreSame(first, main.Back());
        }
    }
}
