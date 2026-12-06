using Rayleigh.Sklo.LayerViews.Providers;
using Rayleigh.Sklo.ScreenGroups;
using Rayleigh.Sklo.ScreenGroups.Queues;
using Rayleigh.Sklo.Screens;
using UnityEngine;

namespace Rayleigh.Sklo.ScreenManagers
{
    /// <summary>
    /// Base class of the async screen managers.
    /// </summary>
    /// <typeparam name="TScreen">Base screen type of the flavour.</typeparam>
    /// <typeparam name="TTask">Task type of the flavour.</typeparam>
    public abstract class BaseAsyncScreenManager<TScreen, TTask> : BaseScreenManager where TScreen : BaseScreen
    {
        protected BaseAsyncScreenManager(ILayerViewProvider layerViewProvider, RectTransform viewsParent)
            : base(layerViewProvider, viewsParent)
        {
        }

        /// <summary>
        /// Adds a queue that shows screens in the target group one at a time.
        /// </summary>
        public ScreenQueue<T> AddQueue<T>(AsyncScreenGroup<T, TTask> target) where T : TScreen =>
            AddQueueInternal<T>(target);
    }
}
