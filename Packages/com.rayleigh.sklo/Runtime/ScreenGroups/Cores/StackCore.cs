using System;
using System.Diagnostics.CodeAnalysis;
using Rayleigh.Sklo.Screens;
using UnityEngine;

namespace Rayleigh.Sklo.ScreenGroups.Cores
{
    /// <summary>
    /// Any number of screens, all displayed. Only the top one can be hidden.
    /// Each screen has its own container, ordered by its position in the stack.
    /// </summary>
    internal sealed class StackCore : GroupCore
    {
        public StackCore(BaseScreenGroup group) : base(group)
        {
        }

        [MaybeNull]
        public BaseScreen Top => ScreenList.Count > 0 ? ScreenList[ScreenList.Count - 1] : null;

        public ScreenOperation BeginPush(BaseScreen screen)
        {
            ThrowIfCannotShow(screen);

            var operation = Group.BeginOperation(exclusive: true);
            RectTransform container = null;
            try
            {
                // A new container is the last child, so it is drawn above the containers of the other screens.
                container = BaseScreenGroup.CreateContainer(screen.GetType().Name, Group.Container);
                ScreenList.Add(screen);
                Group.BeginShowScreenInternal(operation, screen, container);
            }
            catch
            {
                ScreenList.Remove(screen);
                if (container)
                    operation.ContainersToDestroy.Add(container);
                Group.AbortOperation(operation);
                throw;
            }

            return operation;
        }

        public ScreenOperation BeginPop()
        {
            if (ScreenList.Count == 0)
                throw new InvalidOperationException("Cannot pop a screen because the stack is empty.");

            var operation = Group.BeginOperation(exclusive: true);
            var top = Top;
            ScreenList.RemoveAt(ScreenList.Count - 1);
            try
            {
                operation.ContainersToDestroy.Add(top.ParentContainer);
                Group.BeginHideScreenInternal(operation, top, ScreenStatus.Discarded);
            }
            catch
            {
                Group.AbortOperation(operation);
                throw;
            }

            return operation;
        }

        /// <summary>
        /// Hides the top screen and shows a new one in a single operation. The new screen reuses the container
        /// of the old one, and transitional layers move to it.
        /// </summary>
        public ScreenOperation BeginReplace(BaseScreen screen)
        {
            ThrowIfCannotShow(screen);
            if (ScreenList.Count == 0)
                throw new InvalidOperationException("Cannot replace a screen because the stack is empty.");

            var operation = Group.BeginOperation(exclusive: true);
            var top = Top;
            var container = top.ParentContainer;
            ScreenList[ScreenList.Count - 1] = screen;
            try
            {
                Group.BeginHideScreenInternal(operation, top, ScreenStatus.Discarded);
                Group.BeginShowScreenInternal(operation, screen, container);
            }
            catch
            {
                ScreenList.Remove(screen);
                operation.ContainersToDestroy.Add(container);
                Group.AbortOperation(operation);
                throw;
            }

            return operation;
        }

        public override ScreenOperation BeginHideAll(bool forDestroy) =>
            BeginHideAllTopDown(exclusive: true, forDestroy);
    }
}
