using System.Collections.Generic;
using Rayleigh.Sklo.LayerViews.Providers;
using Rayleigh.Sklo.ScreenGroups;
using Rayleigh.Sklo.ScreenGroups.Queues;
using UnityEngine;
using Screen = Rayleigh.Sklo.Screens.Screen;

namespace Rayleigh.Sklo.ScreenManagers
{
    /// <summary>
    /// Screen manager of the synchronous flavour.
    /// </summary>
    /// <remarks>
    /// Use <see cref="ScreenManagerExtensions.AddDefaultGroups"/> to create the main, modal and overlay groups.
    /// </remarks>
    public class ScreenManager : BaseScreenManager
    {
        public ScreenManager(ILayerViewProvider layerViewProvider, RectTransform viewsParent)
            : base(layerViewProvider, viewsParent)
        {
        }

        /// <summary>
        /// Adds a slot group: at most one screen, plus history.
        /// </summary>
        /// <param name="ordering">Where the group is placed in z-order. Above all groups by default.</param>
        /// <param name="blocks">
        /// Groups that can't show or hide screens while this group is not idle.
        /// </param>
        /// <param name="layerViewProvider">Layer view provider of the group. The manager's one by default.</param>
        public SlotGroup<TScreen> AddSlot<TScreen>(GroupOrderingOptions ordering = default,
            IEnumerable<BaseScreenGroup> blocks = null, ILayerViewProvider layerViewProvider = null)
            where TScreen : Screen =>
            AddGroup(() => new SlotGroup<TScreen>(this, layerViewProvider), ordering, blocks);

        /// <inheritdoc cref="AddSlot{TScreen}"/>
        public SlotGroup<Screen> AddSlot(GroupOrderingOptions ordering = default,
            IEnumerable<BaseScreenGroup> blocks = null, ILayerViewProvider layerViewProvider = null) =>
            AddSlot<Screen>(ordering, blocks, layerViewProvider);

        /// <summary>
        /// Adds a stack group: any number of screens, all displayed, only the top one can be hidden.
        /// </summary>
        /// <inheritdoc cref="AddSlot{TScreen}"/>
        public StackGroup<TScreen> AddStack<TScreen>(GroupOrderingOptions ordering = default,
            IEnumerable<BaseScreenGroup> blocks = null, ILayerViewProvider layerViewProvider = null)
            where TScreen : Screen =>
            AddGroup(() => new StackGroup<TScreen>(this, layerViewProvider), ordering, blocks);

        /// <inheritdoc cref="AddStack{TScreen}"/>
        public StackGroup<Screen> AddStack(GroupOrderingOptions ordering = default,
            IEnumerable<BaseScreenGroup> blocks = null, ILayerViewProvider layerViewProvider = null) =>
            AddStack<Screen>(ordering, blocks, layerViewProvider);

        /// <summary>
        /// Adds a set group: any number of independent screens.
        /// </summary>
        /// <param name="comparer">Defines the z-order of screens. Insertion order by default.</param>
        /// <inheritdoc cref="AddSlot{TScreen}"/>
        public SetGroup<TScreen> AddSet<TScreen>(IComparer<TScreen> comparer = null,
            GroupOrderingOptions ordering = default, IEnumerable<BaseScreenGroup> blocks = null,
            ILayerViewProvider layerViewProvider = null)
            where TScreen : Screen =>
            AddGroup(() => new SetGroup<TScreen>(this, comparer, layerViewProvider), ordering, blocks);

        /// <inheritdoc cref="AddSet{TScreen}"/>
        public SetGroup<Screen> AddSet(IComparer<Screen> comparer = null, GroupOrderingOptions ordering = default,
            IEnumerable<BaseScreenGroup> blocks = null, ILayerViewProvider layerViewProvider = null) =>
            AddSet<Screen>(comparer, ordering, blocks, layerViewProvider);

        /// <summary>
        /// Adds a queue that shows screens in the target group one at a time.
        /// </summary>
        public ScreenQueue<TScreen> AddQueue<TScreen>(ScreenGroup<TScreen> target) where TScreen : Screen =>
            AddQueueInternal<TScreen>(target);
    }
}
