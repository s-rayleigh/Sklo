using System.Threading.Tasks;

namespace Rayleigh.Sklo.Async.Tasks
{
    internal static class TaskExtensions
    {
        /// <summary>
        /// Explicitly discards a task that is not awaited.
        /// </summary>
        public static void Forget(this Task task)
        {
        }
    }
}
