using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Syncfusion.AI.Contract;

// RFC 8785 (JCS): keys sorted by UTF-16 code units, no insignificant whitespace, strings and
// numbers serialized
// as ECMAScript JSON.stringify does. The one definition behind contextFingerprint
// and, later,
// canonicalKeyHash. Shared vectors: contract/schema/canonical-vectors.json.
/// <summary>
/// Serializes JSON to the canonical form defined by RFC 8785 (JSON Canonicalization Scheme).
/// </summary>
/// <remarks>
/// Object keys are sorted, there is no extra whitespace, and numbers and strings are written the
/// way
/// JavaScript's <c>JSON.stringify</c> writes them. This makes the output byte-identical across the
/// .NET
/// and TypeScript SDKs, which is what allows context fingerprints and cache-key hashes to match.
/// </remarks>
/// <example>
/// <code>
/// string a = JsonCanonicalizer.Serialize(new { b = 1, a = 2 }); // {"a":2,"b":1}
/// string hash = JsonCanonicalizer.Sha256(new { b = 1, a = 2 });
/// </code>
/// </example>
/// <seealso cref="JsonValueListConverter{T}"/>
public static class JsonCanonicalizer
{
    /// <summary>
    /// Writes a JSON element in canonical form.
    /// </summary>
    /// <param name="value">
    /// The element to write.
    /// </param>
    /// <returns>
    /// The canonical JSON text.
    /// </returns>
    /// <seealso cref="JsonCanonicalizer"/>
    public static string Canonicalize(JsonElement value)
    {
        var builder = new StringBuilder();
        Write(builder, value);
        return builder.ToString();
    }

    /// <summary>
    /// Writes any object in canonical form, using <see cref="JsonWireFormat.Options"/> first.
    /// </summary>
    /// <param name="value">
    /// The object to write.
    /// </param>
    /// <returns>
    /// The canonical JSON text.
    /// </returns>
    /// <seealso cref="JsonCanonicalizer"/>
    /// <seealso cref="JsonWireFormat"/>
    public static string Canonicalize(object? value) => Canonicalize(JsonSerializer.SerializeToElement(value, JsonWireFormat.Options));

    /// <summary>
    /// Lowercase hex SHA-256 of the canonical JSON of <paramref name="value"/>.
    /// </summary>
    /// <param name="value">
    /// The object to hash.
    /// </param>
    /// <seealso cref="JsonCanonicalizer"/>
    public static string ComputeSha256(object? value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Canonicalize(value)))).ToLowerInvariant();

    private static void Write(StringBuilder builder, JsonElement value)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Object:
                builder.Append('{');
                var first = true;
                foreach (var property in value.EnumerateObject().OrderBy(p => p.Name, StringComparer.Ordinal))
                {
                    if (!first) builder.Append(',');
                    first = false;
                    WriteString(builder, property.Name);
                    builder.Append(':');
                    Write(builder, property.Value);
                }
                builder.Append('}');
                break;
            case JsonValueKind.Array:
                builder.Append('[');
                var index = 0;
                foreach (var item in value.EnumerateArray())
                {
                    if (index++ > 0) builder.Append(',');
                    Write(builder, item);
                }
                builder.Append(']');
                break;
            case JsonValueKind.String:
                WriteString(builder, value.GetString()!);
                break;
            case JsonValueKind.Number:
                builder.Append(FormatNumber(value));
                break;
            case JsonValueKind.True:
                builder.Append("true");
                break;
            case JsonValueKind.False:
                builder.Append("false");
                break;
            default:
                builder.Append("null");
                break;
        }
    }

    // ECMAScript Number::toString. "R" gives the shortest round-trip digits; the digits and
    // decimal exponent are then laid out by the ECMAScript rules (plain for 1e-6 <= |d| < 1e21,
    // else d.ddde+x).
    private static string FormatNumber(JsonElement number)
    {
        if (number.TryGetInt64(out var integer)) return integer.ToString(CultureInfo.InvariantCulture);
        var d = number.GetDouble();
        if (d == 0) return "0";
        var sign = d < 0 ? "-" : "";
        var round = Math.Abs(d).ToString("R", CultureInfo.InvariantCulture);
        var mantissa = round;
        var exponent = 0;
        var e = round.IndexOf('E');
        if (e >= 0)
        {
            mantissa = round[..e];
            exponent = int.Parse(round[(e + 1)..], CultureInfo.InvariantCulture);
        }
        var point = mantissa.IndexOf('.');
        var digits = mantissa.Replace(".", "");
        var pointPosition = (point < 0 ? mantissa.Length : point) + exponent;
        var leading = digits.Length - digits.TrimStart('0').Length;
        digits = digits.TrimStart('0').TrimEnd('0');
        if (digits.Length == 0) return "0";
        var n = pointPosition - leading;
        var k = digits.Length;
        string result;
        if (k <= n && n <= 21) result = digits + new string('0', n - k);
        else if (0 < n && n <= 21) result = digits[..n] + "." + digits[n..];
        else if (-6 < n && n <= 0) result = "0." + new string('0', -n) + digits;
        else
        {
            var exp = n - 1;
            var expText = (exp < 0 ? "-" : "+") + Math.Abs(exp).ToString(CultureInfo.InvariantCulture);
            result = k == 1 ? digits + "e" + expText : digits[..1] + "." + digits[1..] + "e" + expText;
        }
        return sign + result;
    }

    private static void WriteString(StringBuilder builder, string text)
    {
        builder.Append('"');
        foreach (var c in text)
        {
            switch (c)
            {
                case '"': builder.Append("\\\""); break;
                case '\\': builder.Append("\\\\"); break;
                case '\b': builder.Append("\\b"); break;
                case '\f': builder.Append("\\f"); break;
                case '\n': builder.Append("\\n"); break;
                case '\r': builder.Append("\\r"); break;
                case '\t': builder.Append("\\t"); break;
                default:
                    if (c < 0x20) builder.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                    else builder.Append(c);
                    break;
            }
        }
        builder.Append('"');
    }
}
