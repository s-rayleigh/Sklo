using System;
using System.Collections.Generic;
using Rayleigh.Sklo.Screens;
using UnityEngine;

namespace Rayleigh.Sklo.ScreenGroups.Cores
{
    /// <summary>
    /// Any number of independent screens. Each screen has its own container, ordered by a comparer.
    /// Operations can run concurrently.
    /// </summary>
    internal sealed class SetCore : GroupCore
    {
        private readonly Comparison<BaseScreen> _comparison;

        /// <param name="group">The group.</param>
        /// <param name="comparison">Defines the z-order of screens. Null means insertion order.</param>
        public SetCore(BaseScreenGroup group, Comparison<BaseScreen> comparison) : base(group)
        {
            _comparison = comparison;
        }

        public static Comparison<BaseScreen> ToComparison<TScreen>(IComparer<TScreen> comparer)
            where TScreen : BaseScreen =>
            comparer is null ? null : (a, b) => comparer.Compare((TScreen)a, (TScreen)b);

        public ScreenOperation BeginShow(BaseScreen screen)
        {
            ThrowIfCannotShow(screen);
            Group.ThrowIfCannotBeginOperation(exclusive: false);

            var index = GetInsertIndex(screen);

            var operation = Group.BeginOperation(exclusive: false, validate: false);
            RectTransform container = null;
            try
            {
                container = BaseScreenGroup.CreateContainer(screen.GetType().Name, Group.Container);
                ScreenList.Insert(index, screen);

                // Place the container directly below the container of the next screen. Containers of screens
                // that are being hidden stay where they are.
                if (index + 1 < ScreenList.Count)
                {
                    var nextContainer = ScreenList[index + 1].ParentContainer;
                    if (nextContainer)
                        container.SetSiblingIndex(nextContainer.GetSiblingIndex());
                }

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

        public ScreenOperation BeginHide(BaseScreen screen)
        {
            if (screen is null)
                throw new ArgumentNullException(nameof(screen));

            var index = ScreenList.IndexOf(screen);
            if (index < 0)
                throw new InvalidOperationException("The screen is not displayed in this group.");
            // Set operations run concurrently, so the screen can still be showing.
            screen.ThrowIfNotShown();

            var operation = Group.BeginOperation(exclusive: false);
            ScreenList.RemoveAt(index);
            try
            {
                operation.ContainersToDestroy.Add(screen.ParentContainer);
                Group.BeginHideScreenInternal(operation, screen, ScreenStatus.Discarded);
            }
            catch
            {
                Group.AbortOperation(operation);
                throw;
            }

            return operation;
        }

        public override ScreenOperation BeginHideAll(bool forDestroy) =>
            BeginHideAllTopDown(exclusive: false, forDestroy);

        /// <summary>
        /// Index after the last screen that is not greater than the new one, so equal screens keep insertion order.
        /// </summary>
        private int GetInsertIndex(BaseScreen screen)
        {
            var index = ScreenList.Count;
            if (_comparison is null)
                return index;
            while (index > 0 && _comparison(ScreenList[index - 1], screen) > 0)
                index--;
            return index;
        }
    }
}
