namespace Rayleigh.Sklo.Screens
{
    /// <summary>
    /// Where a screen is in its lifetime.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The screen group changes statuses at fixed points of its operations. <see cref="Showing"/> and
    /// <see cref="Hiding"/> are set and notified when an operation begins, before the group's "before" events.
    /// The final statuses, <see cref="Shown"/>, <see cref="InHistory"/> and <see cref="Discarded"/>, are set once
    /// the operation has ended, before the group's screen "after" events. All final statuses of an operation are
    /// set before the first one is notified.
    /// </para>
    /// <para>
    /// Handlers of <see cref="Showing"/> and <see cref="Hiding"/> run while the operation is in progress. One
    /// that throws aborts the operation, and starting another operation in the same slot or stack throws.
    /// Handlers of final statuses can start the next operation, including in the same group. That operation
    /// notifies its own changes right away, so the remaining notifications of the first operation arrive after
    /// them.
    /// </para>
    /// <para>
    /// An exception thrown by a handler is rethrown to the caller of the operation. If the operation was
    /// aborted, or one of its callbacks threw, the caller gets that exception instead.
    /// </para>
    /// </remarks>
    /// <seealso cref="BaseScreen.Status"/>
    /// <seealso cref="BaseScreen.StatusChanged"/>
    /// <seealso cref="BaseScreen.OnStatusChanged"/>
    public enum ScreenStatus
    {
        /// <summary>
        /// Created but not shown yet.
        /// </summary>
        Created,

        /// <summary>
        /// A show operation is in progress: layers are composed and the show callbacks are running.
        /// </summary>
        Showing,

        /// <summary>
        /// Displayed. The show operation has ended.
        /// </summary>
        Shown,

        /// <summary>
        /// A hide operation is in progress: the hide callbacks are running.
        /// </summary>
        Hiding,

        /// <summary>
        /// Hidden and stored in a slot group's history. Going back can show this instance again.
        /// </summary>
        InHistory,

        /// <summary>
        /// Hidden for good, or never shown because its show was aborted.
        /// </summary>
        /// <remarks>
        /// <para>
        /// The screen won't be used by the framework again, so references to it should be dropped.
        /// </para>
        /// <para>
        /// Destroying a slot group discards the screens in its history. They are notified once the group is
        /// destroyed, and the first exception of their handlers is rethrown to the caller of <c>Destroy</c>.
        /// </para>
        /// </remarks>
        Discarded
    }
}
