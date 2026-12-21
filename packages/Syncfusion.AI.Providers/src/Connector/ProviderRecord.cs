using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Providers;

/// <summary>
/// A registered model provider: its name, kind, model and the function that calls it.
/// </summary>
/// <param name="Name">
/// Name used to look the provider up.
/// </param>
/// <param name="Kind">
/// Provider type, such as <c>openai</c>, <c>azure</c>, <c>anthropic</c>, <c>gemini</c>,
/// <c>bedrock</c>, <c>ollama</c> or <c>foundry-local</c>.
/// </param>
/// <param name="ModelId">
/// Model identifier.
/// </param>
/// <param name="IsLocalOrOnPremises">
/// <c>true</c> if the model runs on the device or on premises. Sensitive data may only go to such
/// providers.
/// </param>
/// <param name="Endpoint">
/// Base address of the provider, or <c>null</c> for the provider default.
/// </param>
/// <param name="DeploymentName">
/// Azure deployment name, or <c>null</c>.
/// </param>
/// <param name="Region">
/// Cloud region, such as the Bedrock region, or <c>null</c>.
/// </param>
/// <param name="Capabilities">
/// What the model can do, or <c>null</c>.
/// </param>
/// <param name="ModelCallback">
/// The function that calls the model, or <c>null</c> if none is set.
/// </param>
/// <param name="StreamingModelCallback">
/// The function that calls the model and streams its answer, or <c>null</c> if the model does not
/// stream. Pass it as <c>streamingModel</c> to <c>SfRunner</c>.
/// </param>
/// <seealso cref="ProviderFactory"/>
internal sealed record ProviderRecord(
    string Name,
    string Kind,
    string ModelId,
[property: System.Text.Json.Serialization.JsonPropertyName("isLocalOrOnPrem")] bool IsLocalOrOnPremises,
    Uri? Endpoint = null,
    string? DeploymentName = null,
    string? Region = null,
    ModelCapabilities? Capabilities = null,
    Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, Task<ModelTurn>>? ModelCallback = null,
    Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, IAsyncEnumerable<ModelChunk>>? StreamingModelCallback = null);
