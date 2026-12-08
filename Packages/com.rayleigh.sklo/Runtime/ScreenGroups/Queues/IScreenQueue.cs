namespace Rayleigh.Sklo.ScreenGroups.Queues
{
    internal interface IScreenQueue
    {
        /// <summary>
        /// Clears the queue and detaches it from its target group. Called when the target is destroyed.
        /// </summary>
        void Detach();
    }
}
