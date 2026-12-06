namespace Rayleigh.Sklo.ScreenGroups
{
    public enum GroupOrderingType
    {
        /// <summary>
        /// Above all existing groups.
        /// </summary>
        Last = 0,

        /// <summary>
        /// Below all existing groups.
        /// </summary>
        First,

        /// <summary>
        /// Directly below the relative group.
        /// </summary>
        Before,

        /// <summary>
        /// Directly above the relative group.
        /// </summary>
        After
    }
}
