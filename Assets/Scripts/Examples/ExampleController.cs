using Rayleigh.Sklo.Layers;
using Rayleigh.Sklo.ScreenGroups;
using Rayleigh.Sklo.ScreenManagers.Hosts;
using Rayleigh.Sklo.Screens;
using Sklo.Examples.Screens;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Sklo.Examples
{
    [DefaultExecutionOrder(1)]
    public sealed class ExampleController : MonoBehaviour
    {
        [SerializeField]
        private ScreenManagerHost _screenManagerHost;

        private LifetimeScope _scope;
        private ExampleGroups _groups;
        private DebugScreen _debugScreen;
        private TestOverlayScreen _testOverlayScreen;

        private void Awake()
        {
            _scope = LifetimeScope.Create(BuildScope, "ExampleScope");
            _groups = _scope.Container.Resolve<ExampleGroups>();

            // Screens and layers are created by the groups, so they are injected right before they are shown.
            _groups.Manager.BeforeScreenShow += InjectScreen;
            _groups.Manager.BeforeLayerShow += InjectLayer;

            _debugScreen = _groups.Overlays.Show<DebugScreen>();
            _groups.Main.SwitchTo<SplashScreen>(excludeFromHistory: true);
        }

        private void OnDestroy()
        {
            if (_groups is not null)
            {
                _groups.Manager.BeforeScreenShow -= InjectScreen;
                _groups.Manager.BeforeLayerShow -= InjectLayer;
            }

            if (_scope != null)
                _scope.Dispose();
        }

        private void BuildScope(IContainerBuilder builder)
        {
            builder.RegisterInstance(_screenManagerHost.Manager);
            builder.Register<ExampleGroups>(Lifetime.Singleton);
        }

        private void InjectScreen(BaseScreen screen, IScreenGroup group) => _scope.Container.Inject(screen);
        private void InjectLayer(BaseScreenLayer layer, IScreenGroup group) => _scope.Container.Inject(layer);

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
