namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// What a provider's response says about itself. Not written to the run record.
    /// </summary>
    /// <param name="Id">
    /// The id the provider gave the response, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="ModelId">
    /// The model that answered, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="Timestamp">
    /// When the provider created the response, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="Headers">
    /// The response headers without credentials (see <see cref="FilterHeaders"/>), or <c>null</c>.
    /// Defaults to <c>null</c>.
    /// </param>
    /// <seealso cref="ModelTurn"/>
    /// <seealso cref="RunResult"/>
    /// <seealso cref="RunStep"/>
    public sealed record ModelResponseMetadata(string? Id = null, string? ModelId = null, DateTimeOffset? Timestamp = null, IReadOnlyDictionary<string, string>? Headers = null)
    {
        /// <summary>
        /// Removes the headers that can carry credentials: <c>authorization</c>, <c>set-cookie</c>,
        /// <c>cookie</c>, <c>proxy-authorization</c>
        /// and any name that contains <c>key</c>, <c>token</c> or <c>secret</c>, whatever the case.
        /// </summary>
        /// <param name="headers">
        /// The response headers.
        /// </param>
        /// <returns>
        /// A copy without those headers, names in lower case.
        /// </returns>
        /// <seealso cref="ModelResponseMetadata"/>
        public static IReadOnlyDictionary<string, string> FilterHeaders(IEnumerable<KeyValuePair<string, string>> headers)
        {
            ArgumentNullException.ThrowIfNull(headers);
            var kept = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var (name, value) in headers)
            {
                var lower = name.ToLowerInvariant();
                if (lower is "authorization" or "set-cookie" or "cookie" or "proxy-authorization"
                    || lower.Contains("key", StringComparison.Ordinal) || lower.Contains("token", StringComparison.Ordinal) || lower.Contains("secret", StringComparison.Ordinal)) continue;
                kept[lower] = value;
            }
            return kept;
        }
    }
}
