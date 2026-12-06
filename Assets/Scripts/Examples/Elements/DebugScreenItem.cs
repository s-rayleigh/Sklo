using System.Linq;
using Rayleigh.Sklo.ScreenGroups;
using Rayleigh.Sklo.Screens;
using TMPro;
using UnityEngine;

namespace Sklo.Examples.Elements
{
    public sealed class DebugScreenItem : MonoBehaviour
    {
        [SerializeField]
        private TMP_Text _screenTypeText;
        
        [SerializeField]
        private TMP_Text _screenNameText;

        [SerializeField]
        private TMP_Text _screenListText;

        [SerializeField]
        private Color _mainScreenColor = Color.black;

        [SerializeField]
        private Color _modalScreenColor = Color.black;

        [SerializeField]
        private Color _overlayScreenColor = Color.black;

        public void Init(BaseScreen screen)
        {
            _screenNameText.text = screen.GetType().Name;
            (_screenTypeText.text, _screenTypeText.color) = screen.Group switch
            {
                ISlotGroup => ("Slot", _mainScreenColor),
                IStackGroup => ("Stack", _modalScreenColor),
                ISetGroup => ("Set", _overlayScreenColor),
                _ => ("None", Color.black)
            };
            var layerNames = screen.Layers.Select(l => l.GetType().Name).ToArray();
            var layerListText = string.Empty;
            for (var i = 0; i < layerNames.Length; i++)
            {
                layerListText += $"– {layerNames[i]}";
                if (i != layerNames.Length - 1)
                    layerListText += "\n";
            }
            _screenListText.text = layerListText;
        }
    }
}