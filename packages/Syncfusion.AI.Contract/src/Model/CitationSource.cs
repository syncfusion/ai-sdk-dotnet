using System.Text.Json.Serialization;

namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// A source that supports part of a model answer.
    /// </summary>
    /// <example>
    /// <code>
    /// var citation = new CitationSource("src-1", "policy.pdf", 4,
    ///     snippet: "Refunds within 30 days");
    /// </code>
    /// </example>
    /// <param name="Id">
    /// Stable identifier of this citation.
    /// </param>
    /// <param name="Index">
    /// Display position, usually the number shown next to the answer text.
    /// </param>
    /// <param name="Title">
    /// Display title of the source.
    /// </param>
    /// <param name="Snippet">
    /// Quoted supporting text, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="Uri">
    /// External link to the source, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="Anchor">
    /// Location inside a document, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="Score">
    /// Relevance score from retrieval, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <seealso cref="CitationPageAnchor"/>
    /// <seealso cref="RunMessage"/>
    [method: JsonConstructor]
    public sealed record CitationSource(
[property: System.Text.Json.Serialization.JsonPropertyName("citationId")] string Id,
        int Index,
        string Title,
        string? Snippet = null,
        string? Uri = null,
        CitationPageAnchor? Anchor = null,
        double? Score = null)
    {
        /// <summary>
        /// Creates a citation from a document page.
        /// </summary>
        /// <param name="sourceId">
        /// Becomes <see cref="Id"/>. Also used as the title when <paramref name="documentId"/> is
        /// <c>null</c>.
        /// </param>
        /// <param name="documentId">
        /// Document identifier, or <c>null</c> for an external-only source.
        /// </param>
        /// <param name="pageNumber">
        /// Page number, also used as <c>Index</c>.
        /// </param>
        /// <param name="externalUri">
        /// External link, or <c>null</c>. Defaults to <c>null</c>.
        /// </param>
        /// <param name="snippet">
        /// Quoted supporting text, or <c>null</c>. Defaults to <c>null</c>.
        /// </param>
        /// <seealso cref="CitationPageAnchor"/>
        public CitationSource(string sourceId, string? documentId, int pageNumber, string? externalUri = null, string? snippet = null)
            : this(sourceId, pageNumber, documentId ?? sourceId, snippet, externalUri, documentId is not null ? new CitationPageAnchor(documentId, pageNumber) : null)
        {
        }

        /// <summary>
        /// Gets <see cref="Id"/>.
        /// </summary>
        /// <seealso cref="CitationSource"/>
        [JsonIgnore]
        public string SourceId => Id;

        /// <summary>
        /// Gets the document identifier from <c>Anchor</c>, or <c>null</c>.
        /// </summary>
        /// <seealso cref="CitationSource"/>
        [JsonIgnore]
        public string? DocumentId => Anchor?.DocumentId;

        /// <summary>
        /// Gets the page number from <c>Anchor</c>, or <c>null</c>.
        /// </summary>
        /// <seealso cref="CitationSource"/>
        [JsonIgnore]
        public int? PageNumber => Anchor?.PageNumber;

        /// <summary>
        /// Gets <c>Uri</c>.
        /// </summary>
        /// <seealso cref="CitationSource"/>
        [JsonIgnore]
        public string? ExternalUri => Uri;
    }
}
