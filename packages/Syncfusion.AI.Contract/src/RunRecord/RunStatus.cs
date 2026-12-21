namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// The lifecycle state of an agent run.
    /// </summary>
    /// <remarks>
    /// A run starts as <see cref="Running"/> and ends in exactly one of the other three states.
    /// </remarks>
    /// <seealso cref="RunRecord"/>
    public enum RunStatus
    {
        /// <summary>
        /// The run is still in progress.
        /// </summary>
        /// <seealso cref="RunStatus"/>
        /// <seealso cref="RunRecord"/>
        /// <seealso cref="RunResult"/>
        Running,
        /// <summary>
        /// The run finished and produced a final answer.
        /// </summary>
        /// <seealso cref="RunStatus"/>
        /// <seealso cref="RunRecord"/>
        /// <seealso cref="RunResult"/>
        Completed,
        /// <summary>
        /// The run stopped because of an error. See <see cref="RunFailureKind"/>.
        /// </summary>
        /// <seealso cref="RunStatus"/>
        /// <seealso cref="RunRecord"/>
        /// <seealso cref="RunResult"/>
        Failed,
        /// <summary>
        /// The run was cancelled before it finished.
        /// </summary>
        /// <seealso cref="RunStatus"/>
        /// <seealso cref="RunRecord"/>
        /// <seealso cref="RunResult"/>
        Cancelled,
    }
}
