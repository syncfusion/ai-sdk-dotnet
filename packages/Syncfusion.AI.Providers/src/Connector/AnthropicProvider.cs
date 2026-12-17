namespace Syncfusion.AI.Providers;

/// <summary>
/// The Anthropic provider, built directly. <c>Name</c> and <c>ModelId</c> are <c>required</c>.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Providers;
///
/// var json = """
/// {"content":[{"type":"text","text":"Rome."}],"stop_reason":"end_turn"}
/// """;
/// var http = new HttpClient(new StubHandler(json));
/// var provider = new AnthropicProvider
/// {
///     Name = "claude",
///     ModelId = "claude-sonnet-5-5",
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
public sealed class AnthropicProvider : BuiltInAIProvider
{
    /// <summary>Gets the model to call.</summary>
    /// <seealso cref="AnthropicProvider"/>
    public required string ModelId { get; init; }

    /// <summary>Gets the API key. Treat it as a secret.</summary>
    /// <seealso cref="AnthropicProvider"/>
    public string? ApiKey { get; init; }

    /// <summary>Gets the address, or <c>null</c> for the Anthropic default.</summary>
    /// <seealso cref="AnthropicProvider"/>
    public Uri? Endpoint { get; init; }

    /// <summary>Gets the most tokens one answer may have, or <c>null</c> for 4096.</summary>
    /// <seealso cref="AnthropicProvider"/>
    public int? MaxTokens { get; init; }

    /// <summary>Gets the <c>anthropic-version</c> header value, or <c>null</c> for
    /// <c>2023-06-01</c>.</summary>
    /// <seealso cref="AnthropicProvider"/>
    public string? ApiVersion { get; init; }

    /// <inheritdoc/>
    public override string Kind => "anthropic";

    private protected override string ModelIdentifier => ModelId;

    private protected override void Validate()
    {
        base.Validate();
        RequireText(ModelId, nameof(ModelId));
        RequireAbsolute(Endpoint, nameof(Endpoint));
    }

    private protected override void Register(ProviderFactory factory) =>
        factory.AddAnthropic(Name, ModelId, ApiKey, Endpoint, maxTokens: MaxTokens, apiVersion: ApiVersion, capabilities: Capabilities);
}
