using Rayleigh.Sklo.ScreenManagers.Hosts;
using Sklo.Examples.Layers;
using Sklo.Examples.Screens;
using UnityEngine;

namespace Sklo.Examples
{
    [DefaultExecutionOrder(1)]
    public sealed class ExampleController : MonoBehaviour
    {
        [SerializeField]
        private ScreenManagerHost _screenManagerHost;

        private ExampleGroups _groups;
        private DebugScreen _debugScreen;
        private TestOverlayScreen _testOverlayScreen;

        private void Awake()
        {
            _groups = new ExampleGroups(_screenManagerHost.Manager);
            _groups.Manager.BeforeLayerShow += (layer, _) =>
            {
                if (layer is IScreenGroupsHolderLayer holder)
                    holder.Groups = _groups;
            };
            _debugScreen = _groups.Overlays.Show<DebugScreen>();
            _groups.Main.SwitchTo<SplashScreen>(excludeFromHistory: true);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.H) && !_groups.Main.IsEmpty)
                _groups.Main.Hide();
            
            if (Input.GetKeyDown(KeyCode.S))
                _groups.Main.SwitchTo<SplashScreen>(excludeFromHistory: true);
            
            if (Input.GetKeyDown(KeyCode.D))
                _debugScreen.ToggleDebugInfo();

            if (Input.GetKeyDown(KeyCode.O))
            {
                if (_testOverlayScreen is null)
                {
                    _testOverlayScreen = _groups.Overlays.Show<TestOverlayScreen>();
                }
                else
                {
                    _testOverlayScreen.Hide();
                    _testOverlayScreen = null;
                }
            }
        }
    }
}
