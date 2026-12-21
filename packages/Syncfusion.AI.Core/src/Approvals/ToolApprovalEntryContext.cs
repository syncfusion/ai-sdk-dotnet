using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// What a per-tool approval function receives.
/// </summary>
/// <param name="Input">
/// The input the model gave.
/// </param>
/// <param name="ToolCallId">
/// The id of the call.
/// </param>
/// <param name="Messages">
/// A copy of the messages the model saw, up to and including the turn that requested the call.
/// </param>
/// <param name="ToolContext">
/// This tool's entry of the run's tools context, or <c>null</c>.
/// </param>
/// <param name="RuntimeContext">
/// The run's runtime context, or <c>null</c>.
/// </param>
/// <seealso cref="ToolApprovalEntry"/>
public sealed record ToolApprovalEntryContext(
    JsonElement Input,
    string ToolCallId,
    IReadOnlyList<RunMessage> Messages,
    JsonElement? ToolContext = null,
    object? RuntimeContext = null)
{
    /// <summary>
    /// Reads the run's runtime context as <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">
    /// The type the run passed.
    /// </typeparam>
    /// <returns>
    /// The context, or <c>default</c> when the run set none or set another type.
    /// </returns>
    /// <seealso cref="ToolApprovalEntryContext"/>
    public T? GetRuntimeContext<T>() => RuntimeContext is T value ? value : default;
}
