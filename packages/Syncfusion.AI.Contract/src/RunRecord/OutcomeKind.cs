namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// How a conversation ended from the user's point of view.
    /// </summary>
    /// <seealso cref="OutcomeRecord"/>
    public enum OutcomeKind
    {
        /// <summary>
        /// The agent solved the problem.
        /// </summary>
        /// <seealso cref="OutcomeKind"/>
        /// <seealso cref="OutcomeRecord"/>
        Resolved,
        /// <summary>
        /// The agent helped, but a person finished the work.
        /// </summary>
        /// <seealso cref="OutcomeKind"/>
        /// <seealso cref="OutcomeRecord"/>
        Assisted,
        /// <summary>
        /// The problem was handed to a person.
        /// </summary>
        /// <seealso cref="OutcomeKind"/>
        /// <seealso cref="OutcomeRecord"/>
        Escalated,
    }
}
