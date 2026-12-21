using System.Text.Json;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// What the model turns of one run returned that the record does not keep: the last provider
/// metadata and each step's response.
/// </summary>
internal sealed class TurnCapture(bool includeRawUsage = false)
{
    /// <summary>
    /// The provider's usage object of each step, as sent. Filled only when raw usage is on.
    /// </summary>
    public List<JsonObject?> RawUsages { get; } = [];

    public bool ShouldIncludeRawUsage => includeRawUsage;

    /// <summary>
    /// True for <c>Stream()</c> with an object or array output: the answer streams live and a
    /// cut-off stream is not repaired.
    /// </summary>
    public bool LiveStructured { get; init; }

    /// <summary>
    /// The last turn's provider metadata.
    /// </summary>
    public IReadOnlyDictionary<string, JsonObject>? Metadata { get; private set; }

    /// <summary>
    /// The provider response of each step, in order. Repair turns are not steps and are left out.
    /// </summary>
    public List<ModelResponseMetadata?> Responses { get; } = [];

    public void Record(IReadOnlyDictionary<string, JsonObject>? metadata, ModelResponseMetadata? response, bool isRepair)
    {
        Metadata = metadata;
        if (isRepair) return;
        if (includeRawUsage)
            RawUsages.Add(metadata is not null && metadata.Values.FirstOrDefault()?["usage"] is JsonObject usage ? (JsonObject)usage.DeepClone() : null);
        Responses.Add(response is { Headers: { } headers } ? response with { Headers = ModelResponseMetadata.FilterHeaders(headers) } : response);
    }
}
