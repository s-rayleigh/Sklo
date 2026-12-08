using System.Linq;
using NUnit.Framework;
using Rayleigh.Sklo.LayerViews;
using Rayleigh.Sklo.ScreenManagers;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Rayleigh.Sklo.Tests
{
    /// <summary>
    /// Creates a screen manager with a test view provider under a new root for each test.
    /// </summary>
    public abstract class ScreenGroupTestBase
    {
        protected GameObject Root;
        protected TestProvider Provider;
        protected ScreenManager Manager;

        [SetUp]
        public void SetUp()
        {
            Log.Entries.Clear();
            AsyncLayerA.Gate = null;
            Root = new GameObject("Root", typeof(RectTransform));
            Provider = new TestProvider();
            Manager = new ScreenManager(Provider, (RectTransform)Root.transform);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(Root);
        }

        protected static string[] ViewOrder(Transform container) =>
            Enumerable.Range(0, container.childCount).Select(i => container.GetChild(i))
                .Where(t => t.GetComponent<ScreenLayerView>()?.Layer is not null)
                .Select(t => t.name).ToArray();
    }
}
