namespace Syncfusion.AI.Providers;

/// <summary>
/// What a model can do, so callers can pick a suitable one.
/// </summary>
/// <param name="CanStream">
/// <c>true</c> if the model can stream text. Defaults to <c>true</c>.
/// </param>
/// <param name="CanProduceStructuredOutput">
/// <c>true</c> if the model can return JSON that follows a schema. Defaults to <c>true</c>.
/// </param>
/// <param name="CanCallTools">
/// <c>true</c> if the model can call tools. Defaults to <c>true</c>.
/// </param>
/// <param name="CanReason">
/// <c>true</c> if the model has a reasoning mode, <c>false</c> if it has none, or <c>null</c> (the
/// default) if that is not known. Only an explicit <c>false</c> stops the reasoning settings from
/// being sent.
/// </param>
/// <param name="CanChooseTool">
/// <c>true</c> if the provider can force or forbid a tool call. Defaults to <c>true</c>;
/// <c>false</c> for Ollama.
/// </param>
/// <param name="CanStrictOutput">
/// <c>true</c> if the provider accepts strict structured output (<c>strict: true</c>); <c>null</c>
/// (the default) means yes for OpenAI and Azure and no for the rest.
/// </param>
/// <param name="Temperature">
/// What the model does with a temperature: <c>"any"</c> takes it, <c>"default-only"</c> and
/// <c>"none"</c> leave it out and warn <c>temperature_unsupported</c>; <c>null</c> (the default)
/// means <c>"default-only"</c> for the <c>o1</c>, <c>o3</c>, <c>o4</c> and <c>gpt-5</c> families on
/// OpenAI and Azure and <c>"any"</c> for the rest.
/// </param>
/// 
/// <seealso cref="OpenAIProvider"/>
public sealed record ModelCapabilities(
[property: System.Text.Json.Serialization.JsonPropertyName("supportsStreaming")] bool CanStream = true,
[property: System.Text.Json.Serialization.JsonPropertyName("supportsStructuredOutput")] bool CanProduceStructuredOutput = true,
[property: System.Text.Json.Serialization.JsonPropertyName("supportsToolCalling")] bool CanCallTools = true,
[property: System.Text.Json.Serialization.JsonPropertyName("supportsReasoning")] bool? CanReason = null,
[property: System.Text.Json.Serialization.JsonPropertyName("supportsToolChoice")] bool CanChooseTool = true,
[property: System.Text.Json.Serialization.JsonPropertyName("supportsStrictOutput")] bool? CanStrictOutput = null,
[property: System.Text.Json.Serialization.JsonPropertyName("temperature")] string? Temperature = null);
