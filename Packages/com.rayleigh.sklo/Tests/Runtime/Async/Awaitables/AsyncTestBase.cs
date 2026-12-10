// Generated from Tests/Runtime/Async/Tasks/AsyncTestBase.cs by Tools/sync-flavours.sh.
// Edit that file and rerun the script instead of this one.

using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Rayleigh.Sklo.Async.Awaitables;
using Rayleigh.Sklo.ScreenGroups;
using Rayleigh.Sklo.Screens;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Rayleigh.Sklo.Tests.Async.Awaitables
{
    /// <summary>
    /// Creates an async screen manager with a test view provider under a new root for each test.
    /// </summary>
    /// <remarks>
    /// Tests don't rely on when continuations run: they wait for operations with <see cref="WaitFor(Op)"/>,
    /// and give pending continuations a few frames with <see cref="Frames"/> before checking that an operation
    /// is still running.
    /// </remarks>
    public abstract class AsyncTestBase
    {
        private const int MaxFrames = 60;

        protected GameObject Root;
        protected TestProvider Provider;
        protected AsyncScreenManager Manager;

        [SetUp]
        public void SetUp()
        {
            Calls.Reset();
            Gates.Reset();
            Root = new GameObject("Root", typeof(RectTransform));
            Provider = new TestProvider();
            Manager = new AsyncScreenManager(Provider, (RectTransform)Root.transform);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Calls.Reset();
            Gates.Reset();
            // Disposing cancels the callbacks that are still held, so the groups finish destroying
            // before their views are destroyed with the root.
            Manager.Dispose();
            yield return WaitFor(() => Manager.Groups.Count == 0);
            Object.Destroy(Root);
        }

        /// <summary>
        /// Waits until the operation completes, or fails the wait after a number of frames.
        /// </summary>
        protected static CustomYieldInstruction WaitFor(Op op) => WaitFor(() => op.IsCompleted);

        protected static CustomYieldInstruction WaitFor(Func<bool> condition) => new WaitFrames(condition, MaxFrames);

        /// <summary>
        /// Lets pending continuations run.
        /// </summary>
        protected static CustomYieldInstruction Frames(int count = 5) => new WaitFrames(() => false, count);

        protected static void AssertSucceeded(Op op)
        {
            Assert.IsTrue(op.IsCompleted, "The operation has not completed.");
            Assert.IsNull(op.Exception, "The operation failed.");
        }

        /// <summary>
        /// Checks that the operation succeeded and returns its result.
        /// </summary>
        protected static T Result<T>(Op<T> op)
        {
            AssertSucceeded(op);
            return op.Result;
        }

        protected static void AssertFailed<TException>(Op op) where TException : Exception
        {
            Assert.IsTrue(op.IsCompleted, "The operation has not completed.");
            Assert.IsInstanceOf<TException>(op.Exception);
        }

        /// <summary>
        /// Records the "after" screen events of a group, such as "ScreenA.AfterShow".
        /// </summary>
        protected static List<string> RecordEvents(IScreenGroup group)
        {
            var events = new List<string>();
            group.AfterScreenShow += screen => events.Add($"{screen.GetType().Name}.AfterShow");
            group.AfterScreenHide += screen => events.Add($"{screen.GetType().Name}.AfterHide");
            return events;
        }

        /// <summary>
        /// Index of the container of the screen's group under the root.
        /// </summary>
        protected int GroupIndex(BaseScreen screen)
        {
            var transform = screen.ParentContainer.transform;
            while (transform.parent != Root.transform)
                transform = transform.parent;
            return transform.GetSiblingIndex();
        }

        private sealed class WaitFrames : CustomYieldInstruction
        {
            private readonly Func<bool> _done;
            private int _framesLeft;

            public WaitFrames(Func<bool> done, int frames)
            {
                _done = done;
                _framesLeft = frames;
            }

            public override bool keepWaiting => !_done() && _framesLeft-- > 0;
        }
    }
}
