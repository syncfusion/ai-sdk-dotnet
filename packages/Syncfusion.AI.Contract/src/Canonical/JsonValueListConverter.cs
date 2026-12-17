using System.Text.Json;
using System.Text.Json.Serialization;

namespace Syncfusion.AI.Contract;

/// <summary>
/// Converts read-only lists to and from JSON arrays. Deserialization returns a
/// <see cref="JsonValueList{T}"/> so records with equal list items can compare by value.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using System.Text.Json;
///
/// var options = new JsonSerializerOptions();
/// options.Converters.Add(new JsonValueListConverter&lt;string&gt;());
///
/// var json = """["a","b"]""";
/// var list = JsonSerializer.Deserialize&lt;IReadOnlyList&lt;string&gt;&gt;(json, options);
/// Console.WriteLine(list!.Count); // 2
/// </code>
/// </example>
/// <typeparam name="T">
/// The item type.
/// </typeparam>
/// <seealso cref="ContextReport"/>
/// <seealso cref="CitationPageAnchor"/>
/// <seealso cref="RunMessage"/>
public sealed class JsonValueListConverter<T> : JsonConverter<IReadOnlyList<T>>
{
    /// <summary>
    /// Creates a converter for a list property or a serializer options instance.
    /// </summary>
    /// <seealso cref="StreamActivity"/>
    public JsonValueListConverter() { }

    /// <summary>
    /// Reads a JSON array as a <see cref="JsonValueList{T}"/>.
    /// </summary>
    /// <param name="reader">
    /// The JSON reader.
    /// </param>
    /// <param name="typeToConvert">
    /// The target read-only list type.
    /// </param>
    /// <param name="options">
    /// The options used to deserialize the list items.
    /// </param>
    /// <returns>
    /// The list, or <c>null</c> when the JSON value is <c>null</c>.
    /// </returns>
    /// <exception cref="JsonException">
    /// The JSON is invalid or incompatible with the list.
    /// </exception>
    /// <seealso cref="JsonValueList{T}.Equals(JsonValueList{T})"/>
    public override IReadOnlyList<T>? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var values = JsonSerializer.Deserialize<List<T>>(ref reader, options);
        return values is null ? null : new JsonValueList<T>(values);
    }

    /// <summary>
    /// Writes a list as a JSON array in enumeration order.
    /// </summary>
    /// <param name="writer">
    /// The JSON writer.
    /// </param>
    /// <param name="value">
    /// The list to write.
    /// </param>
    /// <param name="options">
    /// The options used to serialize the list items.
    /// </param>
    /// <seealso cref="Read(ref Utf8JsonReader, Type, JsonSerializerOptions)"/>
    public override void Write(Utf8JsonWriter writer, IReadOnlyList<T> value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, value as IEnumerable<T>, options);
}
