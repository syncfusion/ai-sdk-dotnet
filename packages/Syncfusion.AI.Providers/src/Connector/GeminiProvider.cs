namespace Syncfusion.AI.Providers;

/// <summary>
/// The Google Gemini provider, built directly. <c>Name</c> and <c>ModelId</c> are <c>required</c>.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Providers;
///
/// var json = """
/// {"candidates":[{"content":{"parts":[{"text":"Rome."}]},"finishReason":"STOP"}]}
/// """;
/// var http = new HttpClient(new StubHandler(json));
/// var provider = new GeminiProvider
/// {
///     Name = "gemini",
///     ModelId = "gemini-2.5-flash",
///     ApiKey = "test-key",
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
public sealed class GeminiProvider : BuiltInAIProvider
{
    /// <summary>Gets the model to call.</summary>
    /// <seealso cref="GeminiProvider"/>
    public required string ModelId { get; init; }

    /// <summary>Gets the API key. Treat it as a secret.</summary>
    /// <seealso cref="GeminiProvider"/>
    public string? ApiKey { get; init; }

    /// <summary>Gets the address, or <c>null</c> for the Gemini default.</summary>
    /// <seealso cref="GeminiProvider"/>
    public Uri? Endpoint { get; init; }

    /// <inheritdoc/>
    public override string Kind => "gemini";

    private protected override string ModelIdentifier => ModelId;

    private protected override void Validate()
    {
        base.Validate();
        RequireText(ModelId, nameof(ModelId));
        RequireAbsolute(Endpoint, nameof(Endpoint));
    }

    private protected override void Register(ProviderFactory factory) =>
        factory.AddGemini(Name, ModelId, ApiKey, Endpoint, capabilities: Capabilities);
}
