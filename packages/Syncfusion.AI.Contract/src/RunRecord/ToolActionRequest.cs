using System.Text.Json;

namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// A tool a person chose in the interface, run without asking the model.
    /// </summary>
    /// <param name="ToolName">
    /// The tool to run.
    /// </param>
    /// <param name="Input">
    /// Arguments for the tool. They come from the client, so they are treated like model-produced
    /// input. Defaults to <c>null</c>.
    /// </param>
    /// <param name="ToolCallId">
    /// The tool call id, or <c>null</c> to use <c>call-a2ui-&lt;actionId&gt;</c>. Defaults to
    /// <c>null</c>.
    /// </param>
    /// <param name="SurfaceId">
    /// The A2UI surface the action came from, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="ActionId">
    /// The action that was triggered, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="ComponentId">
    /// The component that triggered it, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <seealso cref="IRunner"/>
    public sealed record ToolActionRequest(
        string ToolName,
        JsonElement? Input = null,
        string? ToolCallId = null,
        string? SurfaceId = null,
        string? ActionId = null,
        string? ComponentId = null);
}
