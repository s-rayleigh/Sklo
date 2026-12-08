using Rayleigh.Sklo.ScreenGroups;
using Rayleigh.Sklo.LayerViews;
using UnityEngine;
using UnityEngine.UI;

namespace Sklo.Examples.Layers.Views
{
    public sealed class BackgroundLayerView : ScreenLayerView<BackgroundLayerView, BackgroundLayer>
    {
        [SerializeField]
        private Image _backgroundImage;

        [SerializeField]
        private Color _mainBgColor = Color.black;

        [SerializeField]
        private Color _modalBgColor = Color.gray;

        [SerializeField]
        private Color _overlayBgColor = Color.clear;

        public void UpdateColor(IScreenGroup group) => _backgroundImage.color = group switch
        {
            ISlotGroup => _mainBgColor,
            IStackGroup => _modalBgColor,
            ISetGroup => _overlayBgColor,
            _ => _backgroundImage.color
        };
    }
}