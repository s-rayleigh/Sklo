using System;
using System.Collections;
using Rayleigh.Sklo.Layers;
using Sklo.Examples.Layers.Views;
using Sklo.Examples.Screens;
using UnityEngine;
using VContainer;

namespace Sklo.Examples.Layers
{
    public sealed class SplashLayer : ScreenLayer<SplashLayer, SplashLayerView>
    {
        private const float ShowDuration = 3f;
        
        [Inject]
        private ExampleGroups _groups;

        protected override void OnShow()
        {
            base.OnShow();
            View.StartCoroutine(SplashDelay());
        }

        protected override void OnHide()
        {
            base.OnHide();
            View.StopAllCoroutines();
        }

        private IEnumerator SplashDelay()
        {
            var time = ShowDuration;
            while (time > 0f)
            {
                time -= Time.deltaTime;
                View.SetTimeLeft(TimeSpan.FromSeconds(time));
                yield return null;
            }

            _groups.Main.SwitchTo<MainScreen>();
        }
    }
}