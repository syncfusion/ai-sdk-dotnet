using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// What <c>OnToolExecutionEnd</c> receives.
/// </summary>
/// <param name="ToolCall">
/// The call that ended.
/// </param>
/// <param name="Messages">
/// The messages the handler saw, as a copy.
/// </param>
/// <param name="ToolExecutionMs">
/// How long the handler took, in milliseconds.
/// </param>
/// <param name="ToolOutput">
/// What the call returned, or the error it ended with.
/// </param>
/// <param name="ToolContext">
/// The tool's entry of the run's tools context, or <c>null</c> when the run gave the tool none.
/// </param>
/// <seealso cref="CallbackToolCall"/>
/// <seealso cref="ToolExecutionOutput"/>
/// <seealso cref="UpdateHandler"/>
public sealed record ToolExecutionEndEvent(CallbackToolCall ToolCall, IReadOnlyList<RunMessage> Messages, long ToolExecutionMs, ToolExecutionOutput ToolOutput, JsonElement? ToolContext = null);
