using System.Text.Json.Serialization;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core
{
    /// <summary>
    /// The context prepared for one run, ready to add to the prompt.
    /// </summary>
    /// <param name="SystemContextBlock">
    /// Text to add to the system prompt.
    /// </param>
    /// <param name="Fingerprint">
    /// Hash of the context.
    /// </param>
    /// <param name="RequiresLocalModel">
    /// <c>true</c> when the run must use a local model.
    /// </param>
    /// <param name="Report">
    /// The report of what was included and left out.
    /// </param>
    /// <param name="CompactedMessages">
    /// Shortened history, or <c>null</c>.
    /// </param>
    /// <param name="EffectiveToolDeclarations">
    /// Tools available for this run, or <c>null</c>.
    /// </param>
    /// <seealso cref="IContextEngine"/>
    public sealed record ContextResolutionResult(
        string SystemContextBlock,
        string Fingerprint,
        bool RequiresLocalModel,
        ContextReport Report,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<RunMessage>? CompactedMessages = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<ToolDeclaration>? EffectiveToolDeclarations = null);
}
