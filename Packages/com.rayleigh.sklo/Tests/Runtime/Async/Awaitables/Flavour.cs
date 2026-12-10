// The only test source that differs between the async flavours. The other sources of this assembly are generated
// from Tests/Runtime/Async/Tasks by Tools/sync-flavours.sh: edit those and rerun the script instead of editing
// them here.

using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

namespace Rayleigh.Sklo.Tests.Async.Awaitables
{
    /// <summary>
    /// Holds callbacks of test screens and layers until the test releases them or their token is canceled,
    /// like an animation that finishes immediately on cancellation.
    /// </summary>
    public static class Gates
    {
        private static readonly Dictionary<string, List<AwaitableCompletionSource>> Armed = new();
        private static List<AwaitableCompletionSource> _all;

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
                Armed[name] = new List<AwaitableCompletionSource>();
        }

        /// <summary>
        /// Holds every callback until its token is canceled or <see cref="ReleaseAll"/> is called.
        /// </summary>
        public static void ArmAll() => _all = new List<AwaitableCompletionSource>();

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

            var armed = new List<List<AwaitableCompletionSource>>(Armed.Values);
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

        internal static async Awaitable Wait(string name, CancellationToken cancellationToken)
        {
            var waiting = _all ?? (Armed.TryGetValue(name, out var armed) ? armed : null);
            if (waiting is not null)
            {
                // A source per call, so canceling one operation doesn't release the callbacks of others.
                var source = new AwaitableCompletionSource();
                waiting.Add(source);
                using (cancellationToken.Register(() => source.TrySetResult()))
                    await source.Awaitable;
            }

            if (ThrowOnCancel)
                cancellationToken.ThrowIfCancellationRequested();
        }

        private static List<AwaitableCompletionSource> Disarm(string name) =>
            Armed.Remove(name, out var waiting)
                ? waiting
                : throw new ArgumentException($"Gate '{name}' is not armed.", nameof(name));

        private static void Complete(List<AwaitableCompletionSource> waiting)
        {
            foreach (var source in waiting)
                source.TrySetResult();
        }
    }

    /// <summary>
    /// Observes a task of a group, so tests can check its state without awaiting it.
    /// </summary>
    /// <remarks>
    /// An Awaitable can be awaited only once, so the task is awaited here and its outcome is stored.
    /// </remarks>
    public class Op
    {
        public bool IsCompleted { get; private set; }

        /// <summary>
        /// The exception the task finished with, or null if it succeeded or is still running.
        /// </summary>
        public Exception Exception { get; private set; }

        internal void Complete(Exception exception)
        {
            Exception = exception;
            IsCompleted = true;
        }
    }

    /// <inheritdoc />
    public sealed class Op<T> : Op
    {
        private T _result;

        public T Result => IsCompleted && Exception is null
            ? _result
            : throw new InvalidOperationException("The operation has not succeeded.");

        internal void Succeed(T result)
        {
            _result = result;
            Complete(null);
        }
    }

    public static class OpExtensions
    {
        public static Op Track(this Awaitable task)
        {
            var op = new Op();
            Observe(op, task);
            return op;
        }

        public static Op<T> Track<T>(this Awaitable<T> task)
        {
            var op = new Op<T>();
            Observe(op, task);
            return op;
        }

        // async void is safe here: every exception of the task is caught and stored.
        private static async void Observe(Op op, Awaitable task)
        {
            try
            {
                await task;
            }
            catch (Exception exception)
            {
                op.Complete(exception);
                return;
            }

            op.Complete(null);
        }

        private static async void Observe<T>(Op<T> op, Awaitable<T> task)
        {
            T result;
            try
            {
                result = await task;
            }
            catch (Exception exception)
            {
                op.Complete(exception);
                return;
            }

            op.Succeed(result);
        }
    }
}
