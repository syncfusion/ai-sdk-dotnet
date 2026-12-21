namespace Syncfusion.AI.Core;

/// <summary>
/// Which <see cref="Output"/> helper made a spec.
/// </summary>
/// <seealso cref="OutputSchema"/>
/// <seealso cref="Output"/>
public enum OutputKind
{
    /// <summary>
    /// A plain-text answer.
    /// </summary>
    /// <seealso cref="OutputKind"/>
    /// <seealso cref="OutputSchema"/>
    /// <seealso cref="Output"/>
    Text,
    /// <summary>
    /// An object that matches a JSON Schema.
    /// </summary>
    /// <seealso cref="OutputKind"/>
    /// <seealso cref="OutputSchema"/>
    /// <seealso cref="Output"/>
    Object,
    /// <summary>
    /// An array, answered as <c>{ "elements": [...] }</c>.
    /// </summary>
    /// <seealso cref="OutputKind"/>
    /// <seealso cref="OutputSchema"/>
    /// <seealso cref="Output"/>
    Array,
    /// <summary>
    /// One of a fixed list of strings, answered as <c>{ "result": "..." }</c>.
    /// </summary>
    /// <seealso cref="OutputKind"/>
    /// <seealso cref="OutputSchema"/>
    /// <seealso cref="Output"/>
    Choice,
    /// <summary>
    /// Any JSON value, with no schema.
    /// </summary>
    /// <seealso cref="OutputKind"/>
    /// <seealso cref="OutputSchema"/>
    /// <seealso cref="Output"/>
    Json,
}
