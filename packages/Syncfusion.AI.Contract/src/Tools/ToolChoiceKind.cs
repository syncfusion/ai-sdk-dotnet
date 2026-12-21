namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// Which tool the model must call.
    /// </summary>
    /// <seealso cref="ToolChoice"/>
    public enum ToolChoiceKind
    {
        /// <summary>
        /// The model decides (default).
        /// </summary>
        /// <seealso cref="ToolChoiceKind"/>
        /// <seealso cref="ToolChoice"/>
        Auto,
        /// <summary>
        /// The model must not call a tool.
        /// </summary>
        /// <seealso cref="ToolChoiceKind"/>
        /// <seealso cref="ToolChoice"/>
        None,
        /// <summary>
        /// The model must call some tool.
        /// </summary>
        /// <seealso cref="ToolChoiceKind"/>
        /// <seealso cref="ToolChoice"/>
        Required,
        /// <summary>
        /// The model must call the named tool.
        /// </summary>
        /// <seealso cref="ToolChoiceKind"/>
        /// <seealso cref="ToolChoice"/>
        Tool
    }
}
