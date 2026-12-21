namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// Which tool the model must call: auto, none, required, or one named tool.
    /// </summary>
    /// <seealso cref="ModelCallSettings"/>
    public sealed record ToolChoice
    {
        private ToolChoice(ToolChoiceKind kind, string? toolName)
        {
            Kind = kind;
            ToolName = toolName;
        }

        /// <summary>
        /// The model decides.
        /// </summary>
        /// <seealso cref="ToolChoice"/>
        /// <seealso cref="ToolChoiceKind"/>
        public static ToolChoice Auto { get; } = new(ToolChoiceKind.Auto, null);

        /// <summary>
        /// The model must not call a tool.
        /// </summary>
        /// <seealso cref="ToolChoice"/>
        /// <seealso cref="ToolChoiceKind"/>
        public static ToolChoice None { get; } = new(ToolChoiceKind.None, null);

        /// <summary>
        /// The model must call some tool.
        /// </summary>
        /// <seealso cref="ToolChoice"/>
        /// <seealso cref="ToolChoiceKind"/>
        public static ToolChoice Required { get; } = new(ToolChoiceKind.Required, null);

        /// <summary>
        /// The model must call the named tool.
        /// </summary>
        /// <param name="toolName">
        /// The tool name.
        /// </param>
        /// <seealso cref="ToolChoice"/>
        public static ToolChoice Tool(string toolName)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(toolName);
            return new ToolChoice(ToolChoiceKind.Tool, toolName);
        }

        /// <summary>
        /// The kind of choice.
        /// </summary>
        /// <seealso cref="ToolChoice"/>
        /// <seealso cref="ToolChoiceKind"/>
        public ToolChoiceKind Kind { get; }

        /// <summary>
        /// The tool name when <see cref="Kind"/> is <see cref="ToolChoiceKind.Tool"/>, otherwise
        /// <c>null</c>.
        /// </summary>
        /// <seealso cref="ToolChoice"/>
        public string? ToolName { get; }
    }
}
