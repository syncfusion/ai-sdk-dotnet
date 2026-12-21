namespace Syncfusion.AI.Core;

/// <summary>
/// What a run's final answer must be. Build one with <see cref="Output"/>.
/// </summary>
/// <param name="Kind">
/// The helper that made the spec.
/// </param>
/// <param name="Name">
/// The schema name sent to providers that take one. Default: <c>null</c>, which sends
/// <c>structured_output</c>.
/// </param>
/// <param name="Description">
/// What the answer is, sent to the provider with the schema. Default: <c>null</c>.
/// </param>
/// <param name="SchemaJson">
/// The JSON Schema that is sent, with the wrapper when there is one. <c>null</c> for text and JSON.
/// </param>
/// <param name="UnwrapKey">
/// The wrapper property <c>RunResult.Output</c> unwraps, or <c>null</c>.
/// </param>
/// <param name="IsStrict">
/// <c>true</c> when the run asked for strict structured output. Set by the runner, not by the
/// helpers.
/// </param>
/// <seealso cref="OutputKind"/>
/// <seealso cref="Output"/>
/// <seealso cref="RunOptions"/>
public sealed record OutputSchema(OutputKind Kind, string? Name = null, string? Description = null, string? SchemaJson = null, string? UnwrapKey = null, [property: System.Text.Json.Serialization.JsonPropertyName("strict")] bool IsStrict = false);
