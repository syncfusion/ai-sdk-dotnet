using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Providers;

/// <summary>
/// What a streamed answer adds up to.
/// </summary>
internal sealed class StreamedTurn
{
    public string Text { get; set; } = "";
    public string Reasoning { get; set; } = "";
    public List<(string Id, string Name, string ArgumentsJson)> ToolCalls { get; } = [];
    public ModelTokenCounts? TokenCounts { get; set; }
    /// <summary>
    /// The provider's own finish reason, not normalized.
    /// </summary>
    public string? FinishReason { get; set; }
    public string? Refusal { get; set; }
    public string? Model { get; set; }
    public string? SystemFingerprint { get; set; }
}
