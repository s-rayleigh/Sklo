using System;
using System.Linq;
using NUnit.Framework;

namespace Rayleigh.Sklo.Tests
{
    public sealed class ScreenLayerTests : ScreenGroupTestBase
    {
        [Test]
        public void DuplicateLayerTypeThrowsBeforeCreatingView()
        {
            var main = Manager.AddSlot();
            var ex = Assert.Throws<InvalidOperationException>(() => main.SwitchTo<DuplicateLayerScreen>());
            StringAssert.Contains("already added", ex.Message);
            Assert.AreEqual(1, Provider.Created);
            Assert.AreEqual(1, Provider.Released);
            Assert.IsFalse(main.IsBusy);
            Assert.IsTrue(main.IsEmpty);
        }

        [Test]
        public void GetLayerMatchesExactType()
        {
            var main = Manager.AddSlot();
            var screen = main.SwitchTo<LookupScreen>();
            Assert.IsNotNull(screen.A);
            Assert.AreSame(screen.Layers.Single(), screen.A);
            Assert.IsNull(screen.B);
            Assert.IsFalse(screen.HasB);
        }
    }
}
