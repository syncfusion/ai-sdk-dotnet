using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// What <c>OnToolExecutionStart</c> receives.
/// </summary>
/// <param name="ToolCall">
/// The call that starts.
/// </param>
/// <param name="Messages">
/// The messages the handler sees, as a copy.
/// </param>
/// <param name="ToolContext">
/// The tool's entry of the run's tools context, or <c>null</c> when the run gave the tool none.
/// </param>
/// <seealso cref="CallbackToolCall"/>
/// <seealso cref="UpdateHandler"/>
public record ToolExecutionStartEvent(CallbackToolCall ToolCall, IReadOnlyList<RunMessage> Messages, JsonElement? ToolContext = null);
