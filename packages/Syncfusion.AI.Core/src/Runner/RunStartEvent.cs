using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// What <c>OnStart</c> receives.
/// </summary>
/// <param name="RunId">
/// The id of the run.
/// </param>
/// <param name="Model">
/// The model the run starts with.
/// </param>
/// <param name="Settings">
/// The call settings of the run, or <c>null</c> when none are set.
/// </param>
/// <param name="RuntimeContext">
/// The run's runtime context, or <c>null</c> when the run sets none.
/// </param>
/// <seealso cref="CallbackModel"/>
/// <seealso cref="UpdateHandler"/>
public sealed record RunStartEvent(string RunId, CallbackModel Model, ModelCallSettings? Settings, object? RuntimeContext = null)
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
    /// <seealso cref="RunStartEvent"/>
    public T? GetRuntimeContext<T>() => RuntimeContext is T value ? value : default;
}
