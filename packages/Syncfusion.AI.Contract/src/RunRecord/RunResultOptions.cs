using System.Text.Json;
using System.Text.Json.Nodes;

namespace Syncfusion.AI.Contract;

/// <summary>
/// The extra data <see cref="RunResult.From"/> uses, besides the run record, to build a result.
/// </summary>
/// <example>
/// <code>
/// var result = RunResult.From(record, new RunResultOptions { HasOutputSchema = true });
/// </code>
/// </example>
/// <seealso cref="RunResult"/>
public sealed class RunResultOptions
{
    /// <summary>
    /// Tool call inputs as JSON by call id. Without an entry the input is <c>{}</c>. Defaults to
    /// <c>null</c>.
    /// </summary>
    /// <seealso cref="RunResultOptions"/>
    public IReadOnlyDictionary<string, string>? ToolInputsJson { get; init; }

    /// <summary>
    /// Whether an output schema was set, so <see cref="RunResult.Output"/> parses the text.
    /// Defaults to <c>false</c>.
    /// </summary>
    /// <seealso cref="RunResultOptions"/>
    public bool HasOutputSchema { get; init; }

    /// <summary>
    /// The last model turn's provider metadata, or <c>null</c>. Defaults to <c>null</c>.
    /// </summary>
    /// <seealso cref="RunResultOptions"/>
    public IReadOnlyDictionary<string, JsonObject>? ProviderMetadata { get; init; }

    /// <summary>
    /// Raw tool results as JSON by call id. Without an entry <c>RunToolResult.ValueJson</c> is
    /// <c>null</c>. Defaults to <c>null</c>.
    /// </summary>
    /// <seealso cref="RunResultOptions"/>
    public IReadOnlyDictionary<string, string>? ToolValuesJson { get; init; }

    /// <summary>
    /// The wrapper property <see cref="RunResult.Output"/> unwraps (<c>elements</c> or
    /// <c>result</c>), or <c>null</c>. Defaults to <c>null</c>.
    /// </summary>
    /// <seealso cref="RunResultOptions"/>
    public string? OutputKey { get; init; }

    /// <summary>
    /// Changes the parsed answer before <see cref="RunResult.Output"/> unwraps it (strict output
    /// removes the <c>null</c> it asked for), or <c>null</c>. Defaults to <c>null</c>.
    /// </summary>
    /// <seealso cref="RunResultOptions"/>
    public Func<JsonElement, JsonElement>? OutputTransform { get; init; }

    /// <summary>
    /// The provider responses of the last steps, in order. Defaults to <c>null</c>.
    /// </summary>
    /// <seealso cref="RunResultOptions"/>
    public IReadOnlyList<ModelResponseMetadata?>? Responses { get; init; }

    /// <summary>
    /// The provider usage objects of the last steps, in order, when raw usage was on. Defaults to
    /// <c>null</c>.
    /// </summary>
    /// <seealso cref="RunResultOptions"/>
    public IReadOnlyList<JsonObject?>? RawUsages { get; init; }
}
