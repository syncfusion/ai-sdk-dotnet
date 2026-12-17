namespace Syncfusion.AI.Providers;

/// <summary>
/// The Foundry Local provider, built directly. It counts as local unless <c>IsLocalOrOnPrem</c>
/// says otherwise. <c>Name</c>, <c>ModelId</c> and <c>Endpoint</c> are <c>required</c>.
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
/// var provider = new FoundryLocalProvider
/// {
///     Name = "foundry",
///     ModelId = "phi-4",
///     Endpoint = new UriBuilder("http", "127.0.0.1", 5272).Uri,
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
public sealed class FoundryLocalProvider : BuiltInAIProvider
{
    /// <summary>Gets the model to call.</summary>
    /// <seealso cref="FoundryLocalProvider"/>
    public required string ModelId { get; init; }

    /// <summary>Gets the server address.</summary>
    /// <seealso cref="FoundryLocalProvider"/>
    public required Uri Endpoint { get; init; }

    /// <summary>Gets the API key, or <c>null</c>. Treat it as a secret.</summary>
    /// <seealso cref="FoundryLocalProvider"/>
    public string? ApiKey { get; init; }

    /// <inheritdoc/>
    public override string Kind => "foundry-local";

    private protected override string ModelIdentifier => ModelId;

    private protected override void Validate()
    {
        base.Validate();
        RequireText(ModelId, nameof(ModelId));
        RequireAbsolute(Endpoint, nameof(Endpoint));
    }

    private protected override void Register(ProviderFactory factory) =>
        factory.AddFoundryLocal(Name, Endpoint, ModelId, ApiKey, capabilities: Capabilities);
}
