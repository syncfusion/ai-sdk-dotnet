namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// How sensitive a context item is, which decides whether it can be sent to a model.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item><description><c>Public</c>: safe to send anywhere.</description></item>
    /// <item><description><c>Internal</c>: the default; safe to send to approved
    /// models.</description></item>
    /// <item><description><c>MaskPii</c>: personal data is masked before
    /// sending.</description></item>
    /// <item><description><c>ExcludeFromPrompt</c>: never sent to a model.</description></item>
    /// <item><description><c>ConfidentialLocalOnly</c>: only sent to a local or on-premises
    /// model.</description></item>
    /// </list>
    /// </remarks>
    /// <seealso cref="ContextSourceKind"/>
    public enum ContextSensitivityKind
    {
        /// <summary>
        /// Safe to send to any model.
        /// </summary>
        /// <seealso cref="ContextSensitivityKind"/>
        Public,
        /// <summary>
        /// Safe to send to approved models. This is the default.
        /// </summary>
        /// <seealso cref="ContextSensitivityKind"/>
        Internal,
        /// <summary>
        /// Personal data is masked before the item is sent.
        /// </summary>
        /// <seealso cref="ContextSensitivityKind"/>
        MaskPii,
        /// <summary>
        /// Never sent to a model.
        /// </summary>
        /// <seealso cref="ContextSensitivityKind"/>
        ExcludeFromPrompt,
        /// <summary>
        /// Only sent to a local or on-premises model.
        /// </summary>
        /// <seealso cref="ContextSensitivityKind"/>
        ConfidentialLocalOnly,
    }
}
