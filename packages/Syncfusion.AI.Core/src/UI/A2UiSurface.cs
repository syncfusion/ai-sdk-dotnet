using System.Text.Json.Nodes;


namespace Syncfusion.AI.Core;

/// <summary>
/// A surface created by <see cref="A2UiSurfaceController"/>.
/// </summary>
/// <param name="Id">
/// The surface.
/// </param>
/// <param name="CatalogId">
/// The catalog that renders it.
/// </param>
/// <param name="Renderer">
/// The catalog's renderer.
/// </param>
/// <param name="Theme">
/// <c>light</c> or <c>dark</c>, or <c>null</c>.
/// </param>
/// <param name="CssVariables">
/// The CSS variables for the theme. Empty when there is no theme.
/// </param>
/// <param name="IsUnwrapped">
/// <c>true</c> when the content is one child rather than an array.
/// </param>
/// <param name="Children">
/// Copies of the content's children.
/// </param>
/// <seealso cref="A2UiSurfaceRegistry"/>
/// <seealso cref="A2UiSurfaceController"/>
public sealed record A2UiSurface(
[property: System.Text.Json.Serialization.JsonPropertyName("surfaceId")] string Id, string CatalogId, object Renderer, string? Theme,
    IReadOnlyDictionary<string, string> CssVariables, [property: System.Text.Json.Serialization.JsonPropertyName("unwrapped")] bool IsUnwrapped, IReadOnlyList<JsonNode?> Children);
