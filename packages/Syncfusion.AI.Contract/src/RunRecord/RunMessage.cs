using System.Text.Json.Serialization;

namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// One message in a run transcript.
    /// </summary>
    /// <param name="Role">
    /// Who wrote the message.
    /// </param>
    /// <param name="Text">
    /// Message text, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="IsPartial">
    /// <c>true</c> while the message is still streaming. Defaults to <c>false</c>.
    /// </param>
    /// <param name="ToolCallId">
    /// For tool messages, the call this message answers. Defaults to <c>null</c>.
    /// </param>
    /// <param name="ToolName">
    /// For tool messages, the tool that ran. Defaults to <c>null</c>.
    /// </param>
    /// <param name="IsFailed">
    /// <c>true</c> when a tool message reports a failed call. Defaults to <c>false</c>.
    /// </param>
    /// <param name="Reasoning">
    /// Model reasoning text, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="Citations">
    /// Sources that support the text, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="ToolInputJson">
    /// The JSON arguments of the call. Not serialized. Defaults to <c>null</c>.
    /// </param>
    /// <seealso cref="RunMessageKind"/>
    /// <seealso cref="CitationSource"/>
    public sealed record RunMessage(
        RunMessageKind Role,
        string? Text = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)][property: System.Text.Json.Serialization.JsonPropertyName("partial")] bool IsPartial = false,
        string? ToolCallId = null,
        string? ToolName = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)][property: System.Text.Json.Serialization.JsonPropertyName("failed")] bool IsFailed = false,
        string? Reasoning = null,
        [property: JsonConverter(typeof(JsonValueListConverter<CitationSource>))] IReadOnlyList<CitationSource>? Citations = null,
        [property: JsonIgnore] string? ToolInputJson = null);
}
