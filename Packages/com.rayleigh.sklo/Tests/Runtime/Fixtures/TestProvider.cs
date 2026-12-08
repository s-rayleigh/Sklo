using Rayleigh.Sklo.LayerViews;
using Rayleigh.Sklo.LayerViews.Providers;
using UnityEngine;

namespace Rayleigh.Sklo.Tests
{
    public sealed class TestProvider : ILayerViewProvider
    {
        public int Created;
        public int Released;

        public ScreenLayerView Get(LayerViewRequest request, RectTransform parent)
        {
            Created++;
            // Name views after their type and key, so tests can check their order.
            var name = request.ViewType.Name + (request.Key is null ? "" : ":" + request.Key);
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (ScreenLayerView)go.AddComponent(request.ViewType);
        }

        public void Release(ScreenLayerView view)
        {
            Released++;
            Object.Destroy(view.gameObject);
        }
    }
}
