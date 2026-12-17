using System.Text.Json;
using System.Text.Json.Nodes;

namespace Syncfusion.AI.Contract;

/// <summary>
/// Makes tools whose handler gets a typed input instead of a JSON string.
/// </summary>
/// <example>
/// <code>
/// public sealed record WeatherInput(string City, string? Unit = null);
///
/// var weather = ContractTool.Create&lt;WeatherInput, string&gt;(
///     "get_weather", "Weather for a city.",
///     (input, ct) =&gt; Task.FromResult($"Sunny in {input.City}"));
/// </code>
/// </example>
/// <seealso cref="JsonCanonicalizer"/>
public static class ContractTool
{
    /// <summary>
    /// Creates a tool with a typed input and output. The JSON schema comes from
    /// <typeparamref name="TInput"/>, the model's arguments
    /// are deserialized to it with System.Text.Json, and the output is serialized to the result
    /// text (a <c>string</c> output is passed through).
    /// </summary>
    /// <typeparam name="TInput">
    /// The input type. Its public members become the tool's parameters.
    /// </typeparam>
    /// <typeparam name="TOutput">
    /// The output type.
    /// </typeparam>
    /// <param name="name">
    /// Unique tool name.
    /// </param>
    /// <param name="description">
    /// Explanation shown to the model.
    /// </param>
    /// <param name="handler">
    /// Runs the tool with the typed input.
    /// </param>
    /// <param name="inputSchemaJson">
    /// The JSON schema of the input, or <c>null</c> to generate it from
    /// <typeparamref name="TInput"/>. Required on net8.0, which cannot generate a schema without an
    /// extra package. Defaults to <c>null</c>.
    /// </param>
    /// <param name="serializerOptions">
    /// Options for reading the input and writing the output, or <c>null</c> for web defaults.
    /// </param>
    /// <param name="approval">
    /// <see cref="ApprovalRequirement.Required"/> when a person must approve each call. Defaults to
    /// <see cref="ApprovalRequirement.NotRequired"/>.
    /// </param>
    /// <returns>
    /// The tool, ready to pass to <c>SfRunner</c>.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// A name or description is empty, or there is no schema on net8.0.
    /// </exception>
    /// <exception cref="AIException">
    /// <c>tool.schema_unsupported_keyword</c>: the generated schema uses <c>$ref</c> or
    /// <c>$defs</c> (for example a recursive type). Pass <paramref name="inputSchemaJson"/>
    /// instead.
    /// </exception>
    /// <seealso cref="ContractTool"/>
    /// <seealso cref="RunnerTool"/>
    public static RunnerTool Create<TInput, TOutput>(
        string name,
        string description,
        Func<TInput, CancellationToken, Task<TOutput>> handler,
        string? inputSchemaJson = null,
        JsonSerializerOptions? serializerOptions = null,
        ApprovalRequirement approval = ApprovalRequirement.NotRequired)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return CreateCore<TInput, TOutput>(name, description, (input, _, cancellationToken) => handler(input, cancellationToken), inputSchemaJson, serializerOptions, approval);
    }

    /// <summary>
    /// Creates a typed tool whose handler also receives the <see cref="ToolExecutionContext"/> of
    /// the call: the call id, the run and the model-visible history.
    /// Everything else is as in the overload without a context.
    /// </summary>
    /// <typeparam name="TInput">
    /// The input type. Its public members become the tool's parameters.
    /// </typeparam>
    /// <typeparam name="TOutput">
    /// The output type.
    /// </typeparam>
    /// <param name="name">
    /// Unique tool name.
    /// </param>
    /// <param name="description">
    /// Explanation shown to the model.
    /// </param>
    /// <param name="handler">
    /// Runs the tool with the typed input and the call's context.
    /// </param>
    /// <param name="inputSchemaJson">
    /// The JSON schema of the input, or <c>null</c> to generate it. Defaults to <c>null</c>.
    /// </param>
    /// <param name="serializerOptions">
    /// Options for reading the input and writing the output, or <c>null</c> for web defaults.
    /// </param>
    /// <param name="approval">
    /// <see cref="ApprovalRequirement.Required"/> when a person must approve each call. Defaults to
    /// <see cref="ApprovalRequirement.NotRequired"/>.
    /// </param>
    /// <returns>
    /// The tool, ready to pass to <c>SfRunner</c>.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// A name or description is empty, or there is no schema on net8.0.
    /// </exception>
    /// <seealso cref="ContractTool"/>
    /// <seealso cref="RunnerTool"/>
    /// <seealso cref="ToolExecutionContext"/>
    public static RunnerTool Create<TInput, TOutput>(
        string name,
        string description,
        Func<TInput, ToolExecutionContext, CancellationToken, Task<TOutput>> handler,
        string? inputSchemaJson = null,
        JsonSerializerOptions? serializerOptions = null,
        ApprovalRequirement approval = ApprovalRequirement.NotRequired)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return CreateCore<TInput, TOutput>(
            name,
            description,
            (input, context, cancellationToken) => handler(input, context ?? throw new InvalidOperationException($"Tool '{name}' needs a runner call: it ran outside one."), cancellationToken),
            inputSchemaJson,
            serializerOptions,
            approval);
    }

    private static RunnerTool CreateCore<TInput, TOutput>(
        string name,
        string description,
        Func<TInput, ToolExecutionContext?, CancellationToken, Task<TOutput>> handler,
        string? inputSchemaJson,
        JsonSerializerOptions? serializerOptions,
        ApprovalRequirement approval)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        ArgumentNullException.ThrowIfNull(handler);
        var options = serializerOptions ?? DefaultOptions();
        var schema = inputSchemaJson ?? GenerateSchema<TInput>(name, options);

        async Task<string> Run(string inputJson, CancellationToken cancellationToken)
        {
            TInput? input;
            try
            {
                input = JsonSerializer.Deserialize<TInput>(string.IsNullOrWhiteSpace(inputJson) ? "{}" : inputJson, options);
            }
            catch (JsonException ex)
            {
                throw new AIException($"Arguments invalid for tool '{name}': {ex.Message}", AIErrorCodes.ToolInputInvalid, ex);
            }
            if (input is null)
                throw new AIException($"Arguments invalid for tool '{name}': the input is null.", AIErrorCodes.ToolInputInvalid);
            var context = ToolExecutionContext.Current;
            var output = await handler(input, context, cancellationToken).ConfigureAwait(false);
            // R9.8: a stream of preliminary results is not supported; the call fails like any
            // handler error.
            if (output is not null && Array.Exists(output.GetType().GetInterfaces(), i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IAsyncEnumerable<>)))
                throw new AIException("Preliminary tool results are not supported.", AIErrorCodes.ToolHandlerFailed);
            var serialized = ToolResultSerializer.TrySerialize(output, options, out var serializable);
            if (!serializable && context is not null) context.HasUnserializableResult = true;
            else if (context is not null && output is not (null or string or Exception or System.Numerics.BigInteger)) context.ResultValueJson = serialized;
            return serialized;
        }

        return new RunnerTool(new ToolDeclaration(name, description, schema, RequiresApproval: approval == ApprovalRequirement.Required), Run);
    }

    private static JsonSerializerOptions DefaultOptions() => TypeSchemaGenerator.DefaultOptions();

    private static string GenerateSchema<TInput>(string name, JsonSerializerOptions options)
    {
#if NET9_0_OR_GREATER
        return TypeSchemaGenerator.TryGenerate(typeof(TInput), options)
            ?? throw new AIException(
                $"Tool '{name}' has an input type whose schema needs '$ref' or '$defs', which tool schemas do not support. Pass inputSchemaJson.",
                AIErrorCodes.ToolSchemaUnsupportedKeyword);
#else
        throw new ArgumentException($"Tool '{name}' needs inputSchemaJson: this target framework cannot generate a JSON schema from the input type.", nameof(name));
#endif
    }
}
