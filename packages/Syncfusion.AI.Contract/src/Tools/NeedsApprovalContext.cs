using System.Text.Json;

namespace Syncfusion.AI.Contract;

/// <summary>
/// What a <c>NeedsApprovalPredicate</c> receives with the tool input.
/// </summary>
/// <param name="Input">
/// The input the model gave.
/// </param>
/// <param name="ToolCallId">
/// The id of the call being checked.
/// </param>
/// <param name="Messages">
/// A read-only snapshot of the messages the model saw, up to and including the turn that requested
/// the call.
/// </param>
/// <param name="Context">
/// This tool's entry of the run's <c>ToolsContext</c>, or <c>null</c> when the run gave the tool
/// none.
/// </param>
/// <seealso cref="RunMessage"/>
public sealed record NeedsApprovalContext(JsonElement Input, string ToolCallId, IReadOnlyList<RunMessage> Messages, JsonElement? Context = null);
