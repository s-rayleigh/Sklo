using Cysharp.Threading.Tasks;
using Rayleigh.Sklo.ScreenGroups;

namespace Rayleigh.Sklo.Async.UniTasks
{
    /// <summary>
    /// The part of the flavour that depends on its task type beyond its name. Every flavour has its own
    /// <c>Flavour</c> class with the same members, so the rest of the flavour's code is the same in all of them.
    /// </summary>
    /// <remarks>
    /// <para>Public members must not have "Task" in their names.</para>
    /// <para>
    /// There is no <c>Forget</c> here: UniTask has its own, which passes an exception to
    /// <c>UniTaskScheduler.UnobservedTaskException</c>.
    /// </para>
    /// </remarks>
    internal static class Flavour
    {
        /// <summary>
        /// A completed task, for the default implementations of the callbacks.
        /// </summary>
        public static UniTask Completed() => UniTask.CompletedTask;

        /// <summary>
        /// Finishes when the last operation of the group in progress ends.
        /// </summary>
        public static UniTask WhenOperationsCompleted(BaseScreenGroup group)
        {
            var source = new UniTaskCompletionSource();

            group.OperationsCompleted += OnCompleted;
            return source.Task;

            void OnCompleted()
            {
                group.OperationsCompleted -= OnCompleted;
                source.TrySetResult();
            }
        }
    }
}
