using Rayleigh.Sklo.Layers;
using Sklo.Examples.Layers.Views;
using UnityEngine;

namespace Sklo.Examples.Layers
{
    public sealed class QuitConfirmationLayer : ScreenLayer<QuitConfirmationLayer, QuitConfirmationLayerView>
    {
        public void HideScreen() => Screen.Hide();

        public void CloseApp()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.ExitPlaymode();
#else
            Application.Quit();
#endif
        }
    }
}