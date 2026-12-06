using System.Diagnostics.CodeAnalysis;
using Rayleigh.Sklo.Screens;

namespace Rayleigh.Sklo.ScreenGroups
{
    /// <summary>
    /// Read-only view of a slot group: at most one screen, plus history.
    /// </summary>
    public interface ISlotGroup : IScreenGroup
    {
        [MaybeNull]
        BaseScreen Current { get; }

        bool CanGoBack { get; }
    }
}
