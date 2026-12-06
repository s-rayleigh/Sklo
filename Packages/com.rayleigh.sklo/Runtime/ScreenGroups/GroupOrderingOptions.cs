using System;
using System.Diagnostics.CodeAnalysis;

namespace Rayleigh.Sklo.ScreenGroups
{
    /// <summary>
    /// Where a new group is placed in z-order. The default value means <see cref="GroupOrderingType.Last"/>.
    /// </summary>
    /// <remarks>
    /// The relative group is used only when the new group is created. It is not stored, so destroying it later
    /// does not affect the order of the groups placed relative to it.
    /// </remarks>
    public readonly struct GroupOrderingOptions
    {
        public GroupOrderingType Type { get; }

        /// <summary>
        /// Group to place the new group next to. Only for <see cref="GroupOrderingType.Before"/>
        /// and <see cref="GroupOrderingType.After"/>.
        /// </summary>
        [MaybeNull]
        public BaseScreenGroup RelativeGroup { get; }

        private GroupOrderingOptions(GroupOrderingType type, BaseScreenGroup relativeGroup)
        {
            Type = type;
            RelativeGroup = relativeGroup;
        }

        public static GroupOrderingOptions Last() => new(GroupOrderingType.Last, null);

        public static GroupOrderingOptions First() => new(GroupOrderingType.First, null);

        public static GroupOrderingOptions Before(BaseScreenGroup group) =>
            new(GroupOrderingType.Before, group ?? throw new ArgumentNullException(nameof(group)));

        public static GroupOrderingOptions After(BaseScreenGroup group) =>
            new(GroupOrderingType.After, group ?? throw new ArgumentNullException(nameof(group)));
    }
}
