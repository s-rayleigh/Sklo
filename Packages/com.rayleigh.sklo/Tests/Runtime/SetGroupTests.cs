using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Rayleigh.Sklo.Tests
{
    public sealed class SetGroupTests : ScreenGroupTestBase
    {
        [Test]
        public void ComparerOrdering()
        {
            var overlays = Manager.AddSet<PriorityScreen>(
                Comparer<PriorityScreen>.Create((x, y) => x.Priority.CompareTo(y.Priority)));
            var p2 = overlays.Show<P2>();
            var p1 = overlays.Show<P1>();
            var p3 = overlays.Show<P3>();
            var p2b = overlays.Show<P2>();
            CollectionAssert.AreEqual(new PriorityScreen[] { p1, p2, p2b, p3 }, overlays.Screens);
            var order = new PriorityScreen[] { p1, p2, p2b, p3 }.Select(s => s.ParentContainer.GetSiblingIndex())
                .ToArray();
            CollectionAssert.AreEqual(order.OrderBy(i => i).ToArray(), order);

            overlays.Hide(p2);
            CollectionAssert.AreEqual(new PriorityScreen[] { p1, p2b, p3 }, overlays.Screens);
            overlays.HideAll();
            Assert.IsTrue(overlays.IsEmpty);
        }
    }
}
