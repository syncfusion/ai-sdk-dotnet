using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Syncfusion.AI.Contract
{
    // Canonical serialization (contract/schema/README.md): nulls omitted, default-false booleans
    // omitted, RFC 3339 UTC timestamps.
    /// <summary>
    /// The shared JSON settings and helpers for the contract's canonical format.
    /// </summary>
    /// <remarks>
    /// The canonical format omits <c>null</c> values, omits <c>false</c> flags that default to
    /// <c>false</c>,
    /// writes enums in kebab-case and writes timestamps as RFC 3339 UTC.
    /// </remarks>
    /// <seealso cref="JsonCanonicalizer"/>
    public static class JsonWireFormat
    {
        /// <summary>
        /// RFC 3339 UTC with a Z suffix and exactly three fractional digits.
        /// </summary>
        /// <param name="value">
        /// The time.
        /// </param>
        /// <seealso cref="JsonWireFormat"/>
        public static string FormatTimestamp(DateTimeOffset value) =>
            value.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>
        /// Gets the serializer options for the canonical contract format.
        /// </summary>
        /// <seealso cref="JsonWireFormat"/>
        public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web)
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
#if NET9_0_OR_GREATER
            Converters = { new JsonStringEnumConverter(JsonNamingPolicy.KebabCaseLower) },
#else
            Converters = { new ContractEnumConverterFactory() },
#endif
        };
    }
}
