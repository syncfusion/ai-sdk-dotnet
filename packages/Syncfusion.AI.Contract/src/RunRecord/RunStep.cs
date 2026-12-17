namespace Syncfusion.AI.Contract;

/// <summary>
/// One model call of the tool loop, with the tool calls it caused.
/// </summary>
/// <param name="Index">
/// 0-based, continuing across a pause and resume.
/// </param>
/// <param name="Text">
/// The answer text of the step, or an empty string.
/// </param>
/// <param name="ToolCalls">
/// The tool calls of the step.
/// </param>
/// <param name="ToolResults">
/// The results of those calls.
/// </param>
/// <param name="Usage">
/// The tokens of the model call.
/// </param>
/// <param name="FinishReason">
/// Why the call stopped, or <c>null</c>. Defaults to <c>null</c>.
/// </param>
/// <param name="Provider">
/// The provider, or <c>null</c>. Defaults to <c>null</c>.
/// </param>
/// <param name="ModelId">
/// The model, or <c>null</c>. Defaults to <c>null</c>.
/// </param>
/// <param name="Warnings">
/// The warning codes of the step's model span and tool spans, sorted, without duplicates. Defaults
/// to none.
/// </param>
/// <seealso cref="RunToolCall"/>
/// <seealso cref="RunToolResult"/>
/// <seealso cref="RunUsage"/>
public sealed record RunStep(int Index, string Text, IReadOnlyList<RunToolCall> ToolCalls,
    IReadOnlyList<RunToolResult> ToolResults, RunUsage Usage, FinishReason? FinishReason = null,
    string? Provider = null, string? ModelId = null, IReadOnlyList<string>? Warnings = null)
{
    /// <summary>
    /// The warning codes of the step, sorted, without duplicates. Empty when there are none.
    /// </summary>
    /// <seealso cref="RunStep"/>
    public IReadOnlyList<string> Warnings { get; init; } = Warnings ?? [];

    /// <summary>
    /// What the provider said about the step's response, or <c>null</c>. It is not stored:
    /// <c>null</c> on a result built from a record, and on steps before a pause.
    /// </summary>
    /// <seealso cref="RunStep"/>
    /// <seealso cref="ModelResponseMetadata"/>
    public ModelResponseMetadata? Response { get; init; }
}
