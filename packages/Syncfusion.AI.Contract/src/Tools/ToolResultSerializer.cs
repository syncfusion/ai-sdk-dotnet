using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Syncfusion.AI.Contract;

/// <summary>
/// Turns the value a tool handler returned into the text the model reads.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
///
/// var json = ToolResultSerializer.TrySerialize(new { city = "Rome" }, null, out var serializable);
/// Console.WriteLine($"{json} {serializable}"); // {"city":"Rome"} True
/// </code>
/// </example>
/// <seealso cref="ToolInputStreamScope"/>
public static class ToolResultSerializer
{
    /// <summary>
    /// Writes a tool result as text. <c>null</c> becomes <c>""</c>; a string is kept; a
    /// <c>BigInteger</c> becomes its digits, and as a nested
    /// value a string; an <c>Exception</c> becomes the JSON of its redacted <c>{ name, message
    /// }</c>; any other value becomes its JSON.
    /// </summary>
    /// <param name="value">
    /// What the handler returned.
    /// </param>
    /// <param name="options">
    /// The serializer options, or <c>null</c> for web defaults.
    /// </param>
    /// <param name="serializable">
    /// Set to <c>false</c> when the value has no JSON form, such as a circular value, and
    /// <c>object.ToString</c> was used.
    /// </param>
    /// <returns>
    /// The text.
    /// </returns>
    /// <seealso cref="ToolResultSerializer"/>
    public static string TrySerialize(object? value, JsonSerializerOptions? options, out bool serializable)
    {
        serializable = true;
        switch (value)
        {
            case null:
                return "";
            case string text:
                return text;
            case BigInteger big:
                return big.ToString();
            case Exception error:
                return JsonSerializer.Serialize(new { name = error.GetType().Name, message = CredentialRedactor.Redact(error.Message) });
        }
        try
        {
            return JsonSerializer.Serialize(value, value.GetType(), WithBigInteger(options));
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException or InvalidOperationException)
        {
            serializable = false;
            return value.ToString() ?? "";
        }
    }

    private static JsonSerializerOptions WithBigInteger(JsonSerializerOptions? options)
    {
        var copy = new JsonSerializerOptions(options ?? new JsonSerializerOptions(JsonSerializerDefaults.Web));
        copy.Converters.Add(new BigIntegerAsStringConverter());
        return copy;
    }

    private sealed class BigIntegerAsStringConverter : JsonConverter<BigInteger>
    {
        public override BigInteger Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            BigInteger.Parse(reader.TokenType == JsonTokenType.String ? reader.GetString()! : reader.GetDecimal().ToString());

        public override void Write(Utf8JsonWriter writer, BigInteger value, JsonSerializerOptions options) => writer.WriteStringValue(value.ToString());
    }
}
