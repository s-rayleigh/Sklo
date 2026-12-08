using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Rayleigh.Sklo.Screens;

namespace Rayleigh.Sklo.ScreenGroups.Cores
{
    /// <summary>
    /// At most one screen, plus history.
    /// </summary>
    internal sealed class SlotCore : GroupCore
    {
        private readonly List<BaseScreen> _history = new();

        /// <summary>
        /// Whether the current screen was shown with "exclude from history". The flag is read when the screen is
        /// left, so it is stored together with the current screen.
        /// </summary>
        private bool _currentExcludedFromHistory;

        public SlotCore(BaseScreenGroup group) : base(group)
        {
        }

        [MaybeNull]
        public BaseScreen Current => ScreenList.Count > 0 ? ScreenList[0] : null;

        public bool CanGoBack => _history.Count > 0;

        /// <returns>The operation, or null if the screen is the same as the current one.</returns>
        public ScreenOperation BeginShow(BaseScreen screen, bool excludeFromHistory)
        {
            ThrowIfCannotShow(screen);
            return Begin(screen, excludeFromHistory, forDestroy: false);
        }

        /// <param name="screen">The screen at the top of the history, or null if the history is empty.</param>
        /// <returns>The operation, or null if the history is empty.</returns>
        public ScreenOperation BeginBack([MaybeNull] out BaseScreen screen)
        {
            if (_history.Count == 0)
            {
                screen = null;
                return null;
            }

            screen = _history[^1];
            return Begin(screen, excludeFromHistory: false, forDestroy: false);
        }

        /// <returns>The operation, or null if the slot is empty.</returns>
        public ScreenOperation BeginHide() =>
            Current is null ? null : Begin(null, excludeFromHistory: false, forDestroy: false);

        public override ScreenOperation BeginHideAll(bool forDestroy) =>
            Current is null ? null : Begin(null, excludeFromHistory: false, forDestroy);

        public override void Clear()
        {
            _history.Clear();
            _currentExcludedFromHistory = false;
        }

        private ScreenOperation Begin([MaybeNull] BaseScreen screen, bool excludeFromHistory, bool forDestroy)
        {
            Group.ThrowIfCannotBeginOperation(exclusive: true, forDestroy);

            var current = Current;

            // Do nothing if the screen is the same as the current one.
            if (current is not null && current.SameAs(screen))
                return null;

            if (!forDestroy)
            {
                if (_history.Count > 0 && _history[^1].SameAs(screen))
                    // Returned to the screen we have been before. Works like "back" and keeps duplicates out.
                    _history.RemoveAt(_history.Count - 1);
                else if (current is not null && !_currentExcludedFromHistory)
                    // Store the screen so we can return to it.
                    _history.Add(current);
            }

            var operation = Group.BeginOperation(exclusive: true, forDestroy, validate: false);
            try
            {
                ScreenList.Clear();
                _currentExcludedFromHistory = false;

                if (current is not null)
                    Group.BeginHideScreenInternal(operation, current);

                if (screen is not null)
                {
                    ScreenList.Add(screen);
                    _currentExcludedFromHistory = excludeFromHistory;
                    Group.BeginShowScreenInternal(operation, screen, Group.Container);
                }
            }
            catch
            {
                ScreenList.Clear();
                Group.AbortOperation(operation);
                throw;
            }

            return operation;
        }
    }
}
