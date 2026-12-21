using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Net.Http;
using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The <c>telemetry</c> option of <see cref="SfRunner"/>. Passing it turns live spans and metrics
/// on. They reach a listener only when
/// the host enables the source and the meter, for example with <c>AddSource("Syncfusion.AI")</c>
/// and <c>AddMeter("Syncfusion.AI")</c>.
/// Prompt, answer and tool text are left out unless <see cref="ShouldRecordInputs"/> or
/// <see cref="ShouldRecordOutputs"/> is <c>true</c>.
/// </summary>
/// <seealso cref="SfRunner"/>
public sealed record TelemetryOptions
{
    /// <summary>
    /// Export the prompt and the tool arguments. Off by default, unlike the Vercel AI SDK. <see
    /// cref="RunOptions.ShouldRecordInputs"/> overrides it for one run.
    /// </summary>
    /// <seealso cref="TelemetryOptions"/>
    [System.Text.Json.Serialization.JsonPropertyName("recordInputs")]
    public bool ShouldRecordInputs { get; init; } = false;

    /// <summary>
    /// Export the answer and the tool results. Off by default, unlike the Vercel AI SDK. <see
    /// cref="RunOptions.ShouldRecordOutputs"/> overrides it for one run.
    /// </summary>
    /// <seealso cref="TelemetryOptions"/>
    [System.Text.Json.Serialization.JsonPropertyName("recordOutputs")]
    public bool ShouldRecordOutputs { get; init; } = false;

    /// <summary>
    /// Mask private data in recorded content first. On by default; only used with
    /// <see cref="ShouldRecordInputs"/> or <see cref="ShouldRecordOutputs"/>.
    /// </summary>
    /// <seealso cref="TelemetryOptions"/>
    [System.Text.Json.Serialization.JsonPropertyName("redact")]
    public bool ShouldRedact { get; init; } = true;

    /// <summary>
    /// The feature of your application the runs belong to; becomes <c>sf.ai.feature</c>. Default:
    /// <c>null</c>.
    /// </summary>
    /// <seealso cref="TelemetryOptions"/>
    public string? Feature { get; init; }

    /// <summary>
    /// Prices that turn token counts into <c>sf.ai.cost.estimated_usd</c> and
    /// <c>sf.ai.cost.usd</c>. Default: <c>null</c>, which records no cost.
    /// </summary>
    /// <seealso cref="TelemetryOptions"/>
    public IReadOnlyList<ModelPricingTable>? PricingTables { get; init; }

    /// <summary>
    /// The source to create spans on. Default: <c>null</c>, which uses the shared
    /// <c>Syncfusion.AI</c> source.
    /// </summary>
    /// <seealso cref="TelemetryOptions"/>
    public ActivitySource? ActivitySource { get; init; }

    /// <summary>
    /// The meter to create instruments on. Pass one from an <c>IMeterFactory</c> in dependency
    /// injection. Default: <c>null</c>, which uses the shared <c>Syncfusion.AI</c> meter.
    /// </summary>
    /// <seealso cref="TelemetryOptions"/>
    public Meter? Meter { get; init; }

    /// <summary>
    /// Receives the one-time warning when <see cref="ShouldRecordInputs"/> or
    /// <see cref="ShouldRecordOutputs"/> is on. Default: <c>null</c>, which writes it to standard
    /// error.
    /// </summary>
    /// <seealso cref="TelemetryOptions"/>
    public Action<string>? WarningHandler { get; init; }
}
