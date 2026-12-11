using System;
using System.Collections.Generic;
using Rayleigh.Sklo.Callbacks;
using Rayleigh.Sklo.Layers;
using Rayleigh.Sklo.ScreenManagers;
using Rayleigh.Sklo.Screens;

namespace Rayleigh.Sklo.ScreenGroups
{
    /// <summary>
    /// Read-only view of a screen group, independent of its type, flavour and screen type.
    /// </summary>
    public interface IScreenGroup
    {
        /// <summary>
        /// Manager that created the group.
        /// </summary>
        BaseScreenManager Manager { get; }

        /// <summary>
        /// Displayed screens of the group, back to front.
        /// </summary>
        IReadOnlyList<BaseScreen> Screens { get; }

        /// <summary>
        /// No screens are displayed.
        /// </summary>
        bool IsEmpty { get; }

        /// <summary>
        /// An operation is in progress.
        /// </summary>
        bool IsBusy { get; }

        /// <summary>
        /// The group is empty and no operation is in progress.
        /// </summary>
        bool IsIdle { get; }

        /// <summary>
        /// A group that blocks this one is not idle, so screens of this group can't be shown or hidden.
        /// </summary>
        bool IsBlocked { get; }

        event Action<BaseScreenLayer> BeforeLayerShow;
        event Action<BaseScreenLayer> AfterLayerShow;
        event Action<BaseScreenLayer> BeforeLayerHide;
        event Action<BaseScreenLayer> AfterLayerHide;
        event Action<BaseScreen> BeforeScreenShow;
        event Action<BaseScreen> AfterScreenShow;
        event Action<BaseScreen> BeforeScreenHide;
        event Action<BaseScreen> AfterScreenHide;

        /// <summary>
        /// Raised for each screen callback of an operation that threw, once the operation has ended.
        /// </summary>
        event Action<ScreenCallbackFailure> ScreenCallbackFailed;

        /// <summary>
        /// Raised for each layer callback of an operation that threw, once the operation has ended.
        /// </summary>
        event Action<LayerCallbackFailure> LayerCallbackFailed;
    }
}
