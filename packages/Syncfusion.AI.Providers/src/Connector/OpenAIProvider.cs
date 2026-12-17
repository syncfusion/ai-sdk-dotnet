namespace Syncfusion.AI.Providers;

/// <summary>
/// The OpenAI chat-completions provider, built directly. <c>Name</c> and <c>ModelId</c> are
/// <c>required</c>: leaving one out is a compile error.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Providers;
///
/// var json = """
/// {"choices":[{"message":{"role":"assistant","content":"Rome."},"finish_reason":"stop"}]}
/// """;
/// var http = new HttpClient(new StubHandler(json));
/// var provider = new OpenAIProvider
/// {
///     Name = "primary",
///     ModelId = "gpt-4o-mini",
///     ApiKey = "sk-test",
///     HttpClient = http,
/// };
///
/// var messages = new[] { new RunMessage(RunMessageKind.User, "Capital of Italy?") };
/// var turn = await provider.CompleteAsync(messages, [], CancellationToken.None);
/// Console.WriteLine(turn.Text); // Rome.
///
/// // An offline stand-in for the network, so the example needs no key.
/// sealed class StubHandler(string json) : HttpMessageHandler
/// {
///     protected override Task&lt;HttpResponseMessage&gt; SendAsync(
///         HttpRequestMessage request, CancellationToken cancellationToken) =&gt;
///         Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK)
///         {
///             Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json"),
///         });
/// }
/// </code>
/// </example>
/// <seealso cref="ModelCapabilities"/>
public sealed class OpenAIProvider : BuiltInAIProvider
{
    /// <summary>Gets the model to call.</summary>
    /// <seealso cref="OpenAIProvider"/>
    public required string ModelId { get; init; }

    /// <summary>Gets the API key. Treat it as a secret.</summary>
    /// <seealso cref="OpenAIProvider"/>
    public string? ApiKey { get; init; }

    /// <summary>Gets an OpenAI-compatible address, or <c>null</c> for the OpenAI default.</summary>
    /// <seealso cref="OpenAIProvider"/>
    public Uri? Endpoint { get; init; }

    /// <summary>Gets the sampling temperature, or <c>null</c>.</summary>
    /// <seealso cref="OpenAIProvider"/>
    public double? Temperature { get; init; }

    /// <summary>Gets the sampling seed, or <c>null</c>.</summary>
    /// <seealso cref="OpenAIProvider"/>
    public int? Seed { get; init; }

    /// <inheritdoc/>
    public override string Kind => "openai";

    private protected override string ModelIdentifier => ModelId;

    private protected override void Validate()
    {
        base.Validate();
        RequireText(ModelId, nameof(ModelId));
        RequireAbsolute(Endpoint, nameof(Endpoint));
    }

    private protected override void Register(ProviderFactory factory) =>
        factory.AddOpenAI(Name, ModelId, ApiKey, Endpoint, temperature: Temperature, seed: Seed, capabilities: Capabilities);
}
