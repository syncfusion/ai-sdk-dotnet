using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// Settings of <see cref="SfOtelExporter"/>. The same type, passed to
/// <see cref="SfOtelExporter.ExportRun"/>, overrides the content settings for one call.
/// </summary>
/// <seealso cref="SfOtelExporter"/>
public sealed record SfOtelExporterOptions
{
    /// <summary>
    /// Gets the prices of models, used to estimate cost, or <c>null</c>.
    /// </summary>
    /// <seealso cref="SfOtelExporterOptions"/>
    public IEnumerable<ModelPricingTable>? PricingTable { get; init; }

    /// <summary>
    /// Gets the source that creates spans, or <c>null</c> to only return them from
    /// <see cref="SfOtelExporter.ExportRun"/>.
    /// </summary>
    /// <seealso cref="SfOtelExporterOptions"/>
    public System.Diagnostics.ActivitySource? ActivitySource { get; init; }

    /// <summary>
    /// Gets the name of the feature, added to spans, or <c>null</c>.
    /// </summary>
    /// <seealso cref="SfOtelExporterOptions"/>
    public string? Feature { get; init; }

    /// <summary>
    /// Gets the control, added to spans, or <c>null</c>.
    /// </summary>
    /// <seealso cref="SfOtelExporterOptions"/>
    public string? ControlId { get; init; }

    /// <summary>
    /// Gets the provider to use when a span has none, or <c>null</c>.
    /// </summary>
    /// <seealso cref="SfOtelExporterOptions"/>
    public string? DefaultProvider { get; init; }

    /// <summary>
    /// Gets the model to use when a span has none, or <c>null</c>.
    /// </summary>
    /// <seealso cref="SfOtelExporterOptions"/>
    public string? DefaultModelId { get; init; }

    /// <summary>
    /// Gets whether to export the input content attributes that are on a span, masked first.
    /// <c>null</c> means off for an exporter (unlike the Vercel AI SDK) and the exporter's value
    /// for one call.
    /// </summary>
    /// <seealso cref="SfOtelExporterOptions"/>
    public bool? ShouldRecordInputs { get; init; }

    /// <summary>
    /// Gets whether to export the output content attributes that are on a span, masked first.
    /// <c>null</c> means off for an exporter (unlike the Vercel AI SDK) and the exporter's value
    /// for one call.
    /// </summary>
    /// <seealso cref="SfOtelExporterOptions"/>
    public bool? ShouldRecordOutputs { get; init; }

    /// <summary>
    /// Gets whether captured content is masked before it is exported. The default is
    /// <c>true</c>; <c>false</c> exports it unmasked, for a trace store you control.
    /// </summary>
    /// <seealso cref="SfOtelExporterOptions"/>
    public bool ShouldRedact { get; init; } = true;

    /// <summary>
    /// Gets the receiver of the one-time warning when content is exported, or <c>null</c> to
    /// write it to standard error.
    /// </summary>
    /// <seealso cref="SfOtelExporterOptions"/>
    public Action<string>? Warn { get; init; }
}
