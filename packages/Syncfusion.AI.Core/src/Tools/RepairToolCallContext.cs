using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// What a <c>RepairToolCall</c> function receives.
/// </summary>
/// <param name="ToolCall">
/// The call that failed.
/// </param>
/// <param name="Error">
/// Why: <c>tool.not_found</c> or <c>tool.input_invalid</c>.
/// </param>
/// <param name="Tools">
/// The tools of the run, by name.
/// </param>
/// <param name="Messages">
/// A copy of the messages the model saw, up to and including the turn that requested the call.
/// </param>
/// <seealso cref="CallbackToolCall"/>
public sealed record RepairToolCallContext(
    CallbackToolCall ToolCall,
    AIException Error,
    IReadOnlyDictionary<string, ToolDeclaration> Tools,
    IReadOnlyList<RunMessage> Messages);
