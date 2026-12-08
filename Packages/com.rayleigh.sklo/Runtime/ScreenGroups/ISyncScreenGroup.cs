using Rayleigh.Sklo.Screens;

namespace Rayleigh.Sklo.ScreenGroups
{
    /// <summary>
    /// Lets a synchronous screen hide itself from its group.
    /// </summary>
    internal interface ISyncScreenGroup
    {
        void HideScreen(Screen screen);
    }
}
