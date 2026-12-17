namespace Syncfusion.AI.Contract;

/// <summary>
/// What a provider needs to know about the answer a run asks for: the format, a name, a description
/// and whether the schema is strict.
/// </summary>
/// <seealso cref="ModelCallScopes"/>
public sealed class OutputInfoOptions
{
    /// <summary>
    /// Whether the answer is JSON. Defaults to <c>false</c>.
    /// </summary>
    /// <seealso cref="OutputInfoOptions"/>
    public bool IsJson { get; init; }

    /// <summary>
    /// What to call the output for providers that take a name, or <c>null</c>.
    /// </summary>
    /// <seealso cref="OutputInfoOptions"/>
    public string? Name { get; init; }

    /// <summary>
    /// What the answer is, for providers that take a description, or <c>null</c>.
    /// </summary>
    /// <seealso cref="OutputInfoOptions"/>
    public string? Description { get; init; }

    /// <summary>
    /// Whether to ask for strict structured output. Defaults to <c>false</c>.
    /// </summary>
    /// <seealso cref="OutputInfoOptions"/>
    public bool IsStrict { get; init; }
}
