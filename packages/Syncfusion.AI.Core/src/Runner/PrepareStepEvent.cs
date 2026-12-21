using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// What <c>PrepareStep</c> receives before each model call.
/// </summary>
/// <param name="StepNumber">
/// The 0-based step number; it continues across a pause and resume.
/// </param>
/// <param name="Steps">
/// The steps of the run so far.
/// </param>
/// <param name="Messages">
/// The messages the call would send, as a copy.
/// </param>
/// <param name="Model">
/// The model the call would use.
/// </param>
/// <param name="RuntimeContext">
/// The run's runtime context, as <c>PrepareStep</c> last set it, or <c>null</c>.
/// </param>
/// <param name="ToolsContext">
/// The run's tools context, as <c>PrepareStep</c> last set it, or <c>null</c>.
/// </param>
/// <seealso cref="CallbackModel"/>
public sealed record PrepareStepEvent(
    int StepNumber,
    IReadOnlyList<RunStep> Steps,
    IReadOnlyList<RunMessage> Messages,
    CallbackModel Model,
    object? RuntimeContext = null,
    IReadOnlyDictionary<string, JsonElement>? ToolsContext = null)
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
    /// <seealso cref="PrepareStepEvent"/>
    public T? GetRuntimeContext<T>() => RuntimeContext is T value ? value : default;
}
