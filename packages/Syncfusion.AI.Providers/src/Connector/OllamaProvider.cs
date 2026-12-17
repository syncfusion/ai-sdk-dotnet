namespace Syncfusion.AI.Providers;

/// <summary>
/// The Ollama provider, built directly. It counts as local unless <c>IsLocalOrOnPrem</c> says
/// otherwise. <c>Name</c>, <c>ModelId</c> and <c>Endpoint</c> are <c>required</c>.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Providers;
///
/// var json = """
/// {"message":{"role":"assistant","content":"Rome."},"done":true}
/// """;
/// var http = new HttpClient(new StubHandler(json));
/// var provider = new OllamaProvider
/// {
///     Name = "local",
///     ModelId = "llama3.2",
///     Endpoint = new UriBuilder("http", "127.0.0.1", 11434).Uri,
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
public sealed class OllamaProvider : BuiltInAIProvider
{
    /// <summary>Gets the model to call.</summary>
    /// <seealso cref="OllamaProvider"/>
    public required string ModelId { get; init; }

    /// <summary>Gets the server address.</summary>
    /// <seealso cref="OllamaProvider"/>
    public required Uri Endpoint { get; init; }

    /// <inheritdoc/>
    public override string Kind => "ollama";

    private protected override string ModelIdentifier => ModelId;

    private protected override void Validate()
    {
        base.Validate();
        RequireText(ModelId, nameof(ModelId));
        RequireAbsolute(Endpoint, nameof(Endpoint));
    }

    private protected override void Register(ProviderFactory factory) =>
        factory.AddOllama(Name, Endpoint, ModelId, capabilities: Capabilities);
}
