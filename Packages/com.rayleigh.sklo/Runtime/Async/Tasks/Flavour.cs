using System.Threading.Tasks;
using Rayleigh.Sklo.ScreenGroups;

namespace Rayleigh.Sklo.Async.Tasks
{
    /// <summary>
    /// The part of the flavour that depends on its task type beyond its name. Every flavour has its own
    /// <c>Flavour</c> class with the same members, so the rest of the flavour's code is the same in all of them.
    /// </summary>
    /// <remarks>
    /// Public members must not have "Task" in their names.
    /// </remarks>
    internal static class Flavour
    {
        /// <summary>
        /// A completed task, for the default implementations of the callbacks.
        /// </summary>
        public static Task Completed() => Task.CompletedTask;

        /// <summary>
        /// Finishes when the last operation of the group in progress ends.
        /// </summary>
        public static Task WhenOperationsCompleted(BaseScreenGroup group)
        {
            var source = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

            group.OperationsCompleted += OnCompleted;
            return source.Task;

            void OnCompleted()
            {
                group.OperationsCompleted -= OnCompleted;
                source.TrySetResult(true);
            }
        }

        /// <summary>
        /// Explicitly discards a task that is not awaited.
        /// </summary>
        public static void Forget(this Task task)
        {
        }
    }
}
