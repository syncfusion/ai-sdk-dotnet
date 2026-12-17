using System.Text.Json.Nodes;

namespace Syncfusion.AI.Providers;

/// <summary>
/// The wire form of a tool choice for one provider kind (RG-09 D5).
/// </summary>
/// <param name="Fragment">
/// Top-level body keys to set, or <c>null</c> when nothing is sent.
/// </param>
/// <param name="Unsupported">
/// <c>true</c> when the provider cannot honor the choice.
/// </param>
/// <param name="OmitTools">
/// <c>true</c> when the tool list is left out of the request instead.
/// </param>
internal sealed record ToolChoiceMapping(JsonObject? Fragment = null, bool Unsupported = false, bool OmitTools = false);
