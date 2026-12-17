namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// The outcome of a <see cref="RunSpan"/>.
    /// </summary>
    /// <seealso cref="RunSpan"/>
    public enum RunSpanState
    {
        /// <summary>
        /// The step succeeded.
        /// </summary>
        /// <seealso cref="RunSpanState"/>
        /// <seealso cref="RunSpan"/>
        Ok,
        /// <summary>
        /// The step failed.
        /// </summary>
        /// <seealso cref="RunSpanState"/>
        /// <seealso cref="RunSpan"/>
        Error,
        /// <summary>
        /// The step was cancelled.
        /// </summary>
        /// <seealso cref="RunSpanState"/>
        /// <seealso cref="RunSpan"/>
        Cancelled,
    }
}
