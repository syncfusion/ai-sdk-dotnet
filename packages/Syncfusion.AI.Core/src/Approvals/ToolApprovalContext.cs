using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// What a tool approval function receives for one call.
/// </summary>
/// <param name="ToolCall">
/// The call being checked.
/// </param>
/// <param name="Tools">
/// The tools of the run, by name.
/// </param>
/// <param name="Messages">
/// A copy of the messages the model saw, up to and including the turn that requested the call.
/// </param>
/// <param name="ToolsContext">
/// The run's tools context, or <c>null</c>.
/// </param>
/// <param name="RuntimeContext">
/// The run's runtime context, or <c>null</c>.
/// </param>
/// <seealso cref="ToolApprovalCall"/>
public sealed record ToolApprovalContext(
    ToolApprovalCall ToolCall,
    IReadOnlyDictionary<string, ToolDeclaration> Tools,
    IReadOnlyList<RunMessage> Messages,
    IReadOnlyDictionary<string, JsonElement>? ToolsContext = null,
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
    /// <seealso cref="ToolApprovalContext"/>
    public T? GetRuntimeContext<T>() => RuntimeContext is T value ? value : default;
}
