using System.Text.Json.Serialization;

namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// Points to a page, and optionally a region, inside a source document.
    /// </summary>
    /// <remarks>
    /// Citations use anchors to let a UI highlight the exact place an answer came from.
    /// Coordinates are expressed in the document's own page units.
    /// </remarks>
    /// <param name="DocumentId">
    /// Identifier of the source document.
    /// </param>
    /// <param name="PageNumber">
    /// Page number within the document.
    /// </param>
    /// <param name="BoundingBox">
    /// Rectangle on the page, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="SectionId">
    /// Section or bookmark identifier, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="TableCellReference">
    /// Table cell reference such as <c>B3</c>, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="PolygonPoints">
    /// Flat list of polygon coordinates for non-rectangular regions, or <c>null</c>. Defaults to
    /// <c>null</c>.
    /// </param>
    /// <param name="SecondaryAnchors">
    /// Extra anchors when one answer spans several places, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <seealso cref="CitationSource"/>
    public sealed record CitationPageAnchor(
        string DocumentId,
        int PageNumber,
        [property: JsonConverter(typeof(JsonValueListConverter<double>))] IReadOnlyList<double>? BoundingBox = null,
        string? SectionId = null,
[property: System.Text.Json.Serialization.JsonPropertyName("tableCellRef")] string? TableCellReference = null,
        [property: JsonConverter(typeof(JsonValueListConverter<double>))] IReadOnlyList<double>? PolygonPoints = null,
        [property: JsonConverter(typeof(JsonValueListConverter<CitationPageAnchor>))] IReadOnlyList<CitationPageAnchor>? SecondaryAnchors = null);
}
