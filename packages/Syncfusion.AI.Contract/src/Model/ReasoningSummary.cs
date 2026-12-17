namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// Whether the model returns a reasoning summary.
    /// </summary>
    /// <seealso cref="ReasoningSettings"/>
    public enum ReasoningSummary
    {
        /// <summary>
        /// No summary.
        /// </summary>
        /// <seealso cref="ReasoningSummary"/>
        /// <seealso cref="ReasoningSettings"/>
        None,
        /// <summary>
        /// The provider decides.
        /// </summary>
        /// <seealso cref="ReasoningSummary"/>
        /// <seealso cref="ReasoningSettings"/>
        Auto,
        /// <summary>
        /// A detailed summary.
        /// </summary>
        /// <seealso cref="ReasoningSummary"/>
        /// <seealso cref="ReasoningSettings"/>
        Detailed
    }
}
