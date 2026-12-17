namespace Syncfusion.AI.Contract;

/// <summary>
/// What a <c>DescriptionFactory</c> receives.
/// </summary>
/// <param name="StepNumber">
/// The 0-based number of the model call the tool is offered on.
/// </param>
/// <param name="RuntimeContext">
/// The run's runtime context, or <c>null</c>.
/// </param>
/// <seealso cref="ToModelOutputContext"/>
public sealed record DescriptionContext(int StepNumber, object? RuntimeContext = null)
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
    /// <seealso cref="DescriptionContext"/>
    public T? GetRuntimeContext<T>() => RuntimeContext is T value ? value : default;
}
