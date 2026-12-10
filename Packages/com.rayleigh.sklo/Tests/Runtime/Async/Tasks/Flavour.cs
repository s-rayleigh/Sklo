// The only test source that differs between the async flavours. The other sources of this assembly are copied to
// the other flavours with Task renamed: run Tools/sync-flavours.sh after changing them.

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Rayleigh.Sklo.Tests.Async.Tasks
{
    /// <summary>
    /// Holds callbacks of test screens and layers until the test releases them or their token is canceled,
    /// like an animation that finishes immediately on cancellation.
    /// </summary>
    public static class Gates
    {
        private static readonly Dictionary<string, List<TaskCompletionSource<bool>>> Armed = new();
        private static List<TaskCompletionSource<bool>> _all;

        /// <summary>
        /// Callbacks throw <see cref="OperationCanceledException"/> when their token is canceled,
        /// instead of returning normally.
        /// </summary>
        public static bool ThrowOnCancel;

        /// <summary>
        /// Holds the callbacks with these names, such as "LayerA.Show", until <see cref="Release"/>,
        /// <see cref="Cancel"/> or <see cref="Fail"/>.
        /// </summary>
        public static void Arm(params string[] names)
        {
            foreach (var name in names)
                Armed[name] = new List<TaskCompletionSource<bool>>();
        }

        /// <summary>
        /// Holds every callback until its token is canceled or <see cref="ReleaseAll"/> is called.
        /// </summary>
        public static void ArmAll() => _all = new List<TaskCompletionSource<bool>>();

        public static void Release(string name) => Complete(Disarm(name));

        /// <summary>
        /// Makes the held callbacks with this name throw <see cref="OperationCanceledException"/>.
        /// </summary>
        public static void Cancel(string name)
        {
            foreach (var source in Disarm(name))
                source.TrySetCanceled();
        }

        /// <summary>
        /// Makes the held callbacks with this name throw <see cref="InvalidOperationException"/> with the message
        /// "{name} failed.", such as "LayerA.Show failed.".
        /// </summary>
        public static void Fail(string name)
        {
            foreach (var source in Disarm(name))
                source.TrySetException(new InvalidOperationException($"{name} failed."));
        }

        public static void ReleaseAll()
        {
            var all = _all;
            _all = null;
            if (all is not null)
                Complete(all);

            var armed = new List<List<TaskCompletionSource<bool>>>(Armed.Values);
            Armed.Clear();
            foreach (var waiting in armed)
                Complete(waiting);
        }

        /// <summary>
        /// Forgets the gates. Callbacks that are still held wait until their token is canceled.
        /// </summary>
        public static void Reset()
        {
            Armed.Clear();
            _all = null;
            ThrowOnCancel = false;
        }

        internal static async Task Wait(string name, CancellationToken cancellationToken)
        {
            var waiting = _all ?? (Armed.TryGetValue(name, out var armed) ? armed : null);
            if (waiting is not null)
            {
                // A source per call, so canceling one operation doesn't release the callbacks of others.
                var source = new TaskCompletionSource<bool>();
                waiting.Add(source);
                using (cancellationToken.Register(() => source.TrySetResult(true)))
                    await source.Task;
            }

            if (ThrowOnCancel)
                cancellationToken.ThrowIfCancellationRequested();
        }

        private static List<TaskCompletionSource<bool>> Disarm(string name) =>
            Armed.Remove(name, out var waiting)
                ? waiting
                : throw new ArgumentException($"Gate '{name}' is not armed.", nameof(name));

        private static void Complete(List<TaskCompletionSource<bool>> waiting)
        {
            foreach (var source in waiting)
                source.TrySetResult(true);
        }
    }

    /// <summary>
    /// Observes a task of a group, so tests can check its state without awaiting it.
    /// </summary>
    public class Op
    {
        private readonly Task _task;

        internal Op(Task task)
        {
            _task = task;
        }

        public bool IsCompleted => _task.IsCompleted;

        /// <summary>
        /// The exception the task finished with, or null if it succeeded or is still running.
        /// </summary>
        public Exception Exception
        {
            get
            {
                if (!_task.IsCompleted)
                    return null;
                try
                {
                    _task.GetAwaiter().GetResult();
                    return null;
                }
                catch (Exception exception)
                {
                    return exception;
                }
            }
        }
    }

    /// <inheritdoc />
    public sealed class Op<T> : Op
    {
        private readonly Task<T> _task;

        internal Op(Task<T> task) : base(task)
        {
            _task = task;
        }

        public T Result => _task.Status == TaskStatus.RanToCompletion
            ? _task.Result
            : throw new InvalidOperationException("The operation has not succeeded.");
    }

    public static class OpExtensions
    {
        public static Op Track(this Task task) => new(task);

        public static Op<T> Track<T>(this Task<T> task) => new(task);
    }
}
