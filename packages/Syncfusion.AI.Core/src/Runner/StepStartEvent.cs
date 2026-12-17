using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// What <c>OnStepStart</c> receives.
/// </summary>
/// <param name="StepNumber">
/// The 0-based step number, continuing across a pause and resume.
/// </param>
/// <param name="Model">
/// The model the step calls.
/// </param>
/// <param name="Messages">
/// The messages the step starts with, as a copy.
/// </param>
/// <param name="RuntimeContext">
/// The run's runtime context, or <c>null</c> when the run sets none.
/// </param>
/// <seealso cref="CallbackModel"/>
/// <seealso cref="UpdateHandler"/>
public sealed record StepStartEvent(int StepNumber, CallbackModel Model, IReadOnlyList<RunMessage> Messages, object? RuntimeContext = null)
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
    /// <seealso cref="StepStartEvent"/>
    public T? GetRuntimeContext<T>() => RuntimeContext is T value ? value : default;
}
