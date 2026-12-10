// Generated from Runtime/Async/Tasks/AsyncScreenManager.cs by Tools/sync-flavours.sh.
// Edit that file and rerun the script instead of this one.

using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Rayleigh.Sklo.LayerViews.Providers;
using Rayleigh.Sklo.ScreenGroups;
using Rayleigh.Sklo.ScreenManagers;
using UnityEngine;

namespace Rayleigh.Sklo.Async.UniTasks
{
    /// <summary>
    /// Screen manager of the UniTask flavour.
    /// </summary>
    /// <remarks>
    /// Use <see cref="AsyncScreenManagerExtensions.AddDefaultGroups"/> to create the main, modal and overlay groups.
    /// </remarks>
    public class AsyncScreenManager : BaseAsyncScreenManager<AsyncScreen, UniTask>
    {
        public AsyncScreenManager(ILayerViewProvider layerViewProvider, RectTransform viewsParent)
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
        public AsyncSlotGroup<TScreen> AddSlot<TScreen>(GroupOrderingOptions ordering = default,
            IEnumerable<BaseScreenGroup> blocks = null, ILayerViewProvider layerViewProvider = null)
            where TScreen : AsyncScreen =>
            AddGroup(() => new AsyncSlotGroup<TScreen>(this, layerViewProvider), ordering, blocks);

        /// <inheritdoc cref="AddSlot{TScreen}"/>
        public AsyncSlotGroup<AsyncScreen> AddSlot(GroupOrderingOptions ordering = default,
            IEnumerable<BaseScreenGroup> blocks = null, ILayerViewProvider layerViewProvider = null) =>
            AddSlot<AsyncScreen>(ordering, blocks, layerViewProvider);

        /// <summary>
        /// Adds a stack group: any number of screens, all displayed, only the top one can be hidden.
        /// </summary>
        /// <inheritdoc cref="AddSlot{TScreen}"/>
        public AsyncStackGroup<TScreen> AddStack<TScreen>(GroupOrderingOptions ordering = default,
            IEnumerable<BaseScreenGroup> blocks = null, ILayerViewProvider layerViewProvider = null)
            where TScreen : AsyncScreen =>
            AddGroup(() => new AsyncStackGroup<TScreen>(this, layerViewProvider), ordering, blocks);

        /// <inheritdoc cref="AddStack{TScreen}"/>
        public AsyncStackGroup<AsyncScreen> AddStack(GroupOrderingOptions ordering = default,
            IEnumerable<BaseScreenGroup> blocks = null, ILayerViewProvider layerViewProvider = null) =>
            AddStack<AsyncScreen>(ordering, blocks, layerViewProvider);

        /// <summary>
        /// Adds a set group: any number of independent screens.
        /// </summary>
        /// <param name="comparer">Defines the z-order of screens. Insertion order by default.</param>
        /// <inheritdoc cref="AddSlot{TScreen}"/>
        public AsyncSetGroup<TScreen> AddSet<TScreen>(IComparer<TScreen> comparer = null,
            GroupOrderingOptions ordering = default, IEnumerable<BaseScreenGroup> blocks = null,
            ILayerViewProvider layerViewProvider = null)
            where TScreen : AsyncScreen =>
            AddGroup(() => new AsyncSetGroup<TScreen>(this, comparer, layerViewProvider), ordering, blocks);

        /// <inheritdoc cref="AddSet{TScreen}"/>
        public AsyncSetGroup<AsyncScreen> AddSet(IComparer<AsyncScreen> comparer = null,
            GroupOrderingOptions ordering = default, IEnumerable<BaseScreenGroup> blocks = null,
            ILayerViewProvider layerViewProvider = null) =>
            AddSet<AsyncScreen>(comparer, ordering, blocks, layerViewProvider);
    }
}
