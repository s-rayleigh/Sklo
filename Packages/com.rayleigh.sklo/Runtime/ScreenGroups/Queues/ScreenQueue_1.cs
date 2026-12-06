using System;
using System.Collections.Generic;
using Rayleigh.Sklo.Screens;

namespace Rayleigh.Sklo.ScreenGroups.Queues
{
    /// <summary>
    /// Holds pending show requests for a target group and shows them one at a time, when the target is ready:
    /// idle (empty, with no operation in progress) and not blocked.
    /// </summary>
    /// <remarks>
    /// Created with <c>AddQueue</c> of a screen manager. A queue is not a group: it displays nothing itself.
    /// Requests with higher priority are shown first, requests with equal priority keep FIFO order.
    /// Priority only orders pending requests, it never closes a screen that is already displayed.
    /// </remarks>
    public sealed class ScreenQueue<TScreen> : IScreenQueue where TScreen : BaseScreen
    {
        private readonly struct Request
        {
            public readonly TScreen Screen;
            public readonly int Priority;

            public Request(TScreen screen, int priority)
            {
                Screen = screen;
                Priority = priority;
            }
        }

        private readonly List<Request> _pending = new();
        private readonly Action<TScreen, Exception> _onShowFailed;
        private IScreenQueueTarget<TScreen> _target;
        private bool _resolving;

        /// <summary>
        /// Raised when a show started by the queue fails, including a show started immediately by
        /// <see cref="Enqueue{T}"/>.
        /// </summary>
        public event Action<TScreen, Exception> ShowFailed;

        internal ScreenQueue(IScreenQueueTarget<TScreen> target)
        {
            _target = target ?? throw new ArgumentNullException(nameof(target));
            _onShowFailed = OnShowFailed;
            target.Ready += OnTargetReady;
        }

        /// <summary>
        /// Adds a screen to the queue. If the target is ready, the screen is shown immediately.
        /// </summary>
        /// <param name="priority">Higher priority is shown first.</param>
        public void Enqueue<T>(int priority = 0) where T : TScreen, new() => Enqueue(new T(), priority);

        /// <inheritdoc cref="Enqueue{T}"/>
        public void Enqueue<T, TArgs>(TArgs args, int priority = 0) where T : TScreen, IScreenWithArgs<TArgs>, new() =>
            Enqueue(ScreenArgs.Create<T, TArgs>(args), priority);

        /// <summary>
        /// Removes all pending requests.
        /// </summary>
        public void Clear() => _pending.Clear();

        private void Enqueue(TScreen screen, int priority)
        {
            if (_target is null)
                throw new InvalidOperationException("Cannot enqueue a screen because the target group is destroyed.");
            ScreenArgs.ThrowIfMissing(screen);

            var index = _pending.Count;
            while (index > 0 && _pending[index - 1].Priority < priority)
                index--;
            _pending.Insert(index, new Request(screen, priority));

            TryShowNext();
        }

        private void OnTargetReady() => TryShowNext();

        private void TryShowNext()
        {
            // A show that completes synchronously can make the target ready again while it is running.
            // The loop below picks that up, so nested calls do nothing.
            if (_resolving)
                return;

            _resolving = true;
            try
            {
                while (_target is not null && _pending.Count > 0 && _target.IsReady)
                {
                    var screen = _pending[0].Screen;
                    _pending.RemoveAt(0);

                    try
                    {
                        _target.ShowQueued(screen, _onShowFailed);
                    }
                    catch (Exception exception)
                    {
                        OnShowFailed(screen, exception);
                    }
                }
            }
            finally
            {
                _resolving = false;
            }
        }

        // TODO: decide what to do with errors when there is no subscriber.
        private void OnShowFailed(TScreen screen, Exception exception) => ShowFailed?.Invoke(screen, exception);

        void IScreenQueue.Detach()
        {
            _pending.Clear();
            if (_target is not null)
                _target.Ready -= OnTargetReady;
            _target = null;
        }
    }
}
