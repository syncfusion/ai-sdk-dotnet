namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// The state of a stored memory fact.
    /// </summary>
    /// <seealso cref="MemoryEntityFactRecord"/>
    public enum MemoryLifecycleState
    {
        /// <summary>
        /// The fact is in use.
        /// </summary>
        /// <seealso cref="MemoryLifecycleState"/>
        /// <seealso cref="MemoryEntityFactRecord"/>
        Active,
        /// <summary>
        /// The fact may no longer be true and is not recalled by default.
        /// </summary>
        /// <seealso cref="MemoryLifecycleState"/>
        /// <seealso cref="MemoryEntityFactRecord"/>
        Outdated,
        /// <summary>
        /// The fact was deleted.
        /// </summary>
        /// <seealso cref="MemoryLifecycleState"/>
        /// <seealso cref="MemoryEntityFactRecord"/>
        Removed,
    }
}
