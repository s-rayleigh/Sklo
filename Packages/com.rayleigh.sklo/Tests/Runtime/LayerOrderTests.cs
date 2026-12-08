using System.Collections;
using System.Linq;
using NUnit.Framework;
using Rayleigh.Sklo.LayerViews;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rayleigh.Sklo.Tests
{
    public sealed class LayerOrderTests : ScreenGroupTestBase
    {
        private static string[] AllViews(Transform container) =>
            Enumerable.Range(0, container.childCount).Select(i => container.GetChild(i).name.Replace("View", ""))
                .ToArray();

        private static string[] LiveViews(Transform container) =>
            Enumerable.Range(0, container.childCount).Select(i => container.GetChild(i))
                .Where(t => t.GetComponent<ScreenLayerView>()?.Layer is not null)
                .Select(t => t.name.Replace("View", "")).ToArray();

        // Switches from one spec to another and returns the views during the transition (released views are
        // destroyed at the end of the frame, so they are still in the hierarchy) and after it.
        private (string[] During, string[] After, SpecScreen Screen) Transition(string from, string to)
        {
            var main = Manager.AddSlot();
            main.SwitchTo<SpecScreen, string>(from);
            var screen = main.SwitchTo<SpecScreen, string>(to);
            var container = screen.ParentContainer;
            return (AllViews(container), LiveViews(container), screen);
        }

        [Test]
        public void NoTransitionalLayers_NewScreenGoesBelowOld()
        {
            var (during, after, screen) = Transition("N0 N1", "N2 N3");
            CollectionAssert.AreEqual(new[] { "N2", "N3", "N0", "N1" }, during);
            CollectionAssert.AreEqual(new[] { "N2", "N3" }, after);
            CollectionAssert.AreEqual(new[] { "N2", "N3" }, screen.Layers.Select(l => l.GetType().Name));
        }

        [Test]
        public void OutgoingLayersStayAboveTheirReplacements()
        {
            var (during, after, _) = Transition("T0 N0 T1", "T0 N1 T1");
            CollectionAssert.AreEqual(new[] { "T0", "N1", "N0", "T1" }, during);
            CollectionAssert.AreEqual(new[] { "T0", "N1", "T1" }, after);
        }

        [Test]
        public void SwappedTransitionalLayersCarryTheirOldLayers()
        {
            var (during, after, _) = Transition("T0 N0 T1 N1", "T1 T0");
            CollectionAssert.AreEqual(new[] { "T1", "N1", "T0", "N0" }, during);
            CollectionAssert.AreEqual(new[] { "T1", "T0" }, after);
        }

        [Test]
        public void ChangedBackgroundKeyCrossfades()
        {
            var (during, after, _) = Transition("T0:forest T1", "T0:desert T1");
            CollectionAssert.AreEqual(new[] { "T0:desert", "T0:forest", "T1" }, during);
            CollectionAssert.AreEqual(new[] { "T0:desert", "T1" }, after);
        }

        [Test]
        public void ThreeToTenLayers()
        {
            var (during, after, _) = Transition("T0 N0 N1", "T0 T1 N2 N3 N4 N5 N6 N7 N8 N9");
            CollectionAssert.AreEqual(
                new[] { "T0", "T1", "N2", "N3", "N4", "N5", "N6", "N7", "N8", "N9", "N0", "N1" }, during);
            CollectionAssert.AreEqual(new[] { "T0", "T1", "N2", "N3", "N4", "N5", "N6", "N7", "N8", "N9" }, after);
        }

        [Test]
        public void TenToThreeLayers()
        {
            var (during, after, _) = Transition("T0 T1 N2 N3 N4 N5 N6 N7 N8 N9", "T0 N0 N1");
            CollectionAssert.AreEqual(
                new[] { "T0", "N0", "N1", "T1", "N2", "N3", "N4", "N5", "N6", "N7", "N8", "N9" }, during);
            CollectionAssert.AreEqual(new[] { "T0", "N0", "N1" }, after);
        }

        [UnityTest]
        public IEnumerator FinalOrderAfterViewsAreDestroyed()
        {
            var (_, _, screen) = Transition("T1 N0 T0 N1", "T0 N2 T1 N3");
            yield return null;
            var container = screen.ParentContainer;
            CollectionAssert.AreEqual(new[] { "T0", "N2", "T1", "N3" }, AllViews(container));
            CollectionAssert.AreEqual(new[] { "T0", "N2", "T1", "N3" },
                screen.Layers.Select(l => l.View.name.Replace("View", "")));
        }
    }
}
