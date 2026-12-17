using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The provider and model id a step calls.
/// </summary>
/// <param name="Provider">
/// The provider, such as <c>openai</c>. Defaults to <c>null</c>.
/// </param>
/// <param name="ModelId">
/// The model id. Defaults to <c>null</c>.
/// </param>
/// <seealso cref="RunStartEvent"/>
/// <seealso cref="StepStartEvent"/>
/// <seealso cref="PrepareStepEvent"/>
public sealed record CallbackModel(string? Provider = null, string? ModelId = null);
