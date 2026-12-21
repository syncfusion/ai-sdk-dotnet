using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// What a stop condition sees after a step.
/// </summary>
/// <param name="Steps">
/// The steps of the run so far, the one that just finished included.
/// </param>
/// <param name="Usage">
/// The tokens used so far, summed over model calls.
/// </param>
/// <param name="RuntimeContext">
/// The run's runtime context, or <c>null</c> when the run sets none.
/// </param>
/// <seealso cref="ToolErrorPolicy"/>
public sealed record StopConditionContext(IReadOnlyList<RunStep> Steps, RunUsage Usage, object? RuntimeContext = null)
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
    /// <seealso cref="StopConditionContext"/>
    public T? GetRuntimeContext<T>() => RuntimeContext is T value ? value : default;
}
