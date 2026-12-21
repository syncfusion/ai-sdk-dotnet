using System.Text.Json;
using System.Text.Json.Serialization;

namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// A generated UI description that a host renders.
    /// </summary>
    /// <param name="SurfaceId">
    /// Identifier of the surface the UI belongs to.
    /// </param>
    /// <param name="Version">
    /// Schema version of the messages.
    /// </param>
    /// <param name="Messages">
    /// The UI messages, as JSON.
    /// </param>
    /// <param name="RenderTarget">
    /// Where to render it, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="CatalogPaletteId">
    /// Identifier of the component palette it was built for, or <c>null</c>. Defaults to
    /// <c>null</c>.
    /// </param>
    /// <seealso cref="IA2UiCatalogPalette"/>
    public sealed record UIDefinition(
        string SurfaceId,
        string Version,
        [property: JsonConverter(typeof(JsonValueListConverter<JsonElement>))] IReadOnlyList<JsonElement> Messages,
        string? RenderTarget = null,
        string? CatalogPaletteId = null);
}
