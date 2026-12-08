using System.Diagnostics.CodeAnalysis;
using Rayleigh.Sklo.Screens;

namespace Rayleigh.Sklo.ScreenGroups
{
    /// <summary>
    /// Read-only view of a stack group: all screens are displayed, only the top one can be hidden.
    /// </summary>
    public interface IStackGroup : IScreenGroup
    {
        [MaybeNull]
        BaseScreen Top { get; }
    }
}
