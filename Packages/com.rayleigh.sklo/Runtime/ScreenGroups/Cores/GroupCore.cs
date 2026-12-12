using System;
using System.Collections.Generic;
using Rayleigh.Sklo.Screens;

namespace Rayleigh.Sklo.ScreenGroups.Cores
{
    /// <summary>
    /// Type-specific state and Begin methods of a group, shared by the sync and async flavours.
    /// </summary>
    /// <remarks>
    /// Cores work with <see cref="BaseScreen"/>. The public groups cast to their screen type at their boundary,
    /// which is safe because they only accept that type.
    /// Begin methods validate the call, update the state and start an operation. The caller notifies screens
    /// and layers of the operation and then ends it with <see cref="BaseScreenGroup.EndOperation"/>.
    /// </remarks>
    internal abstract class GroupCore
    {
        protected readonly BaseScreenGroup Group;

        /// <summary>
        /// Displayed screens, back to front.
        /// </summary>
        protected readonly List<BaseScreen> ScreenList = new();

        protected GroupCore(BaseScreenGroup group)
        {
            Group = group;
        }

        public IReadOnlyList<BaseScreen> Screens => ScreenList;

        /// <summary>
        /// Begins hiding all screens of the group in a single operation.
        /// </summary>
        /// <param name="forDestroy">The group is being destroyed. Blocking is ignored.</param>
        /// <returns>The operation, or null if the group is empty.</returns>
        public abstract ScreenOperation BeginHideAll(bool forDestroy);

        /// <summary>
        /// Clears the state that is left after all screens are hidden, such as history.
        /// </summary>
        /// <param name="discarded">Receives the screens dropped from that state.</param>
        public virtual void Clear(List<BaseScreen> discarded)
        {
        }

        /// <summary>
        /// Throws unless the screen can be shown: only a <see cref="ScreenStatus.Created"/> screen can.
        /// </summary>
        protected static void ThrowIfCannotShow(BaseScreen screen)
        {
            if (screen is null)
                throw new ArgumentNullException(nameof(screen));
            if (screen.Status != ScreenStatus.Created)
            {
                throw new InvalidOperationException(
                    $"Cannot show the screen because it is {screen.Status}. Only a new screen can be shown.");
            }

            ScreenArgs.ThrowIfMissing(screen);
        }

        /// <summary>
        /// Hides screens that have their own containers from the top down in a single operation.
        /// </summary>
        /// <param name="exclusive">Whether the operation requires that no other operation is in progress.</param>
        /// <param name="forDestroy">The group is being destroyed. Blocking is ignored.</param>
        protected ScreenOperation BeginHideAllTopDown(bool exclusive, bool forDestroy)
        {
            if (ScreenList.Count == 0)
                return null;

            Group.ThrowIfCannotBeginOperation(exclusive, forDestroy);
            // Check every screen first, so the group doesn't hide some of them and skip the rest.
            for (var i = 0; i < ScreenList.Count; i++)
                ScreenList[i].ThrowIfNotShown();

            var operation = Group.BeginOperation(exclusive, forDestroy, validate: false);
            try
            {
                for (var i = ScreenList.Count - 1; i >= 0; i--)
                {
                    var screen = ScreenList[i];
                    ScreenList.RemoveAt(i);
                    operation.ContainersToDestroy.Add(screen.ParentContainer);
                    Group.BeginHideScreenInternal(operation, screen, ScreenStatus.Discarded);
                }
            }
            catch
            {
                Group.AbortOperation(operation);
                throw;
            }

            return operation;
        }
    }
}
