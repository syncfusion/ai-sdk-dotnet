using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The Vercel <c>Output</c> specs: what a run's final answer must be.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Core;
///
/// var turn = new ModelTurn(Text: """{"city":"Rome","country":"Italy"}""");
/// var runner = new SfRunner(new DelegateProvider
/// {
///     Complete = (messages, tools, ct) =&gt; Task.FromResult(turn),
/// })
/// {
///     Output = Output.Object&lt;Place&gt;(),
/// };
///
/// var result = await runner.GenerateAsync("Where is the Colosseum?");
/// var place = result.OutputAs&lt;Place&gt;();
/// Console.WriteLine($"{place?.City}, {place?.Country}"); // Rome, Italy
///
/// public sealed record Place(string City, string Country);
/// </code>
/// </example>
/// <seealso cref="ToolExecutionResult"/>
/// <seealso cref="RunOptions"/>
public static class Output
{
    /// <summary>
    /// A plain-text answer. This is the default.
    /// </summary>
    /// <seealso cref="Output"/>
    /// <seealso cref="OutputSchema"/>
    /// <seealso cref="OutputKind"/>
    public static OutputSchema Text() => new(OutputKind.Text);

    /// <summary>
    /// An object that matches a JSON Schema. <c>RunResult.Output</c> is the parsed object.
    /// </summary>
    /// <param name="schemaJson">
    /// The JSON Schema of the answer.
    /// </param>
    /// <param name="name">
    /// The schema name sent to providers that take one. Default: <c>null</c>.
    /// </param>
    /// <param name="description">
    /// What the answer is. Default: <c>null</c>.
    /// </param>
    /// <returns>
    /// The spec.
    /// </returns>
    /// <seealso cref="Output"/>
    /// <seealso cref="OutputSchema"/>
    public static OutputSchema Object(string schemaJson, string? name = null, string? description = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(schemaJson);
        return new(OutputKind.Object, name, description, schemaJson);
    }

    /// <summary>
    /// An object of type <typeparamref name="T"/>. The JSON Schema comes from the type, so it is
    /// written once. Read the answer with <c>RunResult.OutputAs&lt;T&gt;()</c>.
    /// </summary>
    /// <typeparam name="T">
    /// The answer type. Its public members become the schema properties.
    /// </typeparam>
    /// <param name="name">
    /// The schema name sent to providers that take one. Default: <c>null</c>.
    /// </param>
    /// <param name="description">
    /// What the answer is. Default: <c>null</c>.
    /// </param>
    /// <returns>
    /// The spec.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// This target framework cannot generate a schema (net8.0); use
    /// <see cref="Object(string, string?, string?)"/>.
    /// </exception>
    /// <exception cref="AIException">
    /// <c>tool.schema_unsupported_keyword</c>: the schema needs <c>$ref</c> or <c>$defs</c> (for
    /// example a recursive type).
    /// </exception>
    /// <seealso cref="Output"/>
    /// <seealso cref="OutputSchema"/>
    /// <example>
    /// <code>
    /// public sealed record Invoice(string Number, decimal Total);
    /// var runner = new SfRunner(new DelegateProvider { Complete = model }) { OutputSchema =
    /// Output.Object&lt;Invoice&gt;() };
    /// var invoice = (await runner.GenerateAsync("Read the invoice.")).OutputAs&lt;Invoice&gt;();
    /// </code>
    /// </example>
    public static OutputSchema Object<T>(string? name = null, string? description = null)
    {
#if NET9_0_OR_GREATER
        var schema = TryGenerateSchema(typeof(T))
            ?? throw new AIException($"Output.Object<{typeof(T).Name}>() needs a type whose schema has no '$ref' or '$defs'. Pass the schema to Output.Object(schemaJson).", AIErrorCodes.ToolSchemaUnsupportedKeyword);
        // The exporter marks a reference type as nullable ("type":["object","null"]); the answer
        // itself is never null.
        var root = System.Text.Json.Nodes.JsonNode.Parse(schema)!.AsObject();
        if (root["type"] is System.Text.Json.Nodes.JsonArray { Count: 2 } types && types.Any(t => t?.GetValue<string>() == "null"))
            root["type"] = types.First(t => t?.GetValue<string>() != "null")!.GetValue<string>();
        return new(OutputKind.Object, name, description, root.ToJsonString());
#else
        throw new ArgumentException("Output.Object<T>() cannot generate a JSON schema on this target framework. Pass the schema to Output.Object(schemaJson).");
#endif
    }

    /// <summary>
    /// An array whose items match <paramref name="elementSchemaJson"/>. The model answers <c>{
    /// "elements": [...] }</c>; <c>RunResult.Output</c> is the array.
    /// </summary>
    /// <param name="elementSchemaJson">
    /// The JSON Schema of one item.
    /// </param>
    /// <param name="name">
    /// The schema name sent to providers that take one. Default: <c>null</c>.
    /// </param>
    /// <param name="description">
    /// What the answer is. Default: <c>null</c>.
    /// </param>
    /// <returns>
    /// The spec.
    /// </returns>
    /// <seealso cref="Output"/>
    /// <seealso cref="OutputSchema"/>
    public static OutputSchema Array(string elementSchemaJson, string? name = null, string? description = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(elementSchemaJson);
        return new(OutputKind.Array, name, description,
            $"{{\"type\":\"object\",\"properties\":{{\"elements\":{{\"type\":\"array\",\"items\":{elementSchemaJson}}}}},\"required\":[\"elements\"],\"additionalProperties\":false}}",
            "elements");
    }

    /// <summary>
    /// One of a fixed list of strings. The model answers <c>{ "result": "&lt;option&gt;" }</c>;
    /// <c>RunResult.Output</c> is the string.
    /// </summary>
    /// <param name="options">
    /// The allowed answers. Must not be empty.
    /// </param>
    /// <param name="name">
    /// The schema name sent to providers that take one. Default: <c>null</c>.
    /// </param>
    /// <param name="description">
    /// What the answer is. Default: <c>null</c>.
    /// </param>
    /// <returns>
    /// The spec.
    /// </returns>
    /// <seealso cref="Output"/>
    /// <seealso cref="OutputSchema"/>
    public static OutputSchema Choice(IReadOnlyList<string> options, string? name = null, string? description = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.Count == 0) throw new ArgumentException("Output.Choice() needs a non-empty list of options.", nameof(options));
        var list = string.Join(",", options.Select(o => System.Text.Json.JsonSerializer.Serialize(o)));
        return new(OutputKind.Choice, name, description,
            $"{{\"type\":\"object\",\"properties\":{{\"result\":{{\"type\":\"string\",\"enum\":[{list}]}}}},\"required\":[\"result\"],\"additionalProperties\":false}}",
            "result");
    }

    /// <summary>
    /// Any JSON value, with no schema. <c>RunResult.Output</c> is the parsed value.
    /// </summary>
    /// <param name="name">
    /// The schema name. Default: <c>null</c>.
    /// </param>
    /// <param name="description">
    /// What the answer is. Default: <c>null</c>.
    /// </param>
    /// <returns>
    /// The spec.
    /// </returns>
    /// <seealso cref="Output"/>
    /// <seealso cref="OutputSchema"/>
    /// <seealso cref="OutputKind"/>
    public static OutputSchema Json(string? name = null, string? description = null) => new(OutputKind.Json, name, description);

#if NET9_0_OR_GREATER
    // Same options as RunResult.OutputAs<T>() in Syncfusion.AI.Contract, so the schema matches how
    // the answer is read back.
    private static string? TryGenerateSchema(Type type)
    {
        var options = new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web)
        {
            RespectRequiredConstructorParameters = true,
            TypeInfoResolver = new System.Text.Json.Serialization.Metadata.DefaultJsonTypeInfoResolver(),
        };
        var node = System.Text.Json.Schema.JsonSchemaExporter.GetJsonSchemaAsNode(options, type);
        return ContainsReference(node) ? null : node.ToJsonString();
    }

    private static bool ContainsReference(System.Text.Json.Nodes.JsonNode? node) => node switch
    {
        System.Text.Json.Nodes.JsonObject o => o.Any(p => p.Key is "$ref" or "$defs" || ContainsReference(p.Value)),
        System.Text.Json.Nodes.JsonArray a => a.Any(ContainsReference),
        _ => false,
    };
#endif
}
