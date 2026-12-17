namespace Syncfusion.AI.Providers;

/// <summary>
/// The Amazon Bedrock provider, built directly. <c>Name</c>, <c>ModelId</c> and <c>Region</c> are
/// <c>required</c>.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Providers;
///
/// var json = """
/// {"output":{"message":{"role":"assistant","content":[{"text":"Rome."}]}},"stopReason":"end_turn"}
/// """;
/// var http = new HttpClient(new StubHandler(json));
/// var provider = new BedrockProvider
/// {
///     Name = "bedrock",
///     ModelId = "anthropic.claude-3-haiku",
///     Region = "us-east-1",
///     AccessKeyId = "AKIAEXAMPLE",
///     SecretAccessKey = "secret",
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
public sealed class BedrockProvider : BuiltInAIProvider
{
    /// <summary>Gets the model to call.</summary>
    /// <seealso cref="BedrockProvider"/>
    public required string ModelId { get; init; }

    /// <summary>Gets the AWS region.</summary>
    /// <seealso cref="BedrockProvider"/>
    public required string Region { get; init; }

    /// <summary>Gets a Bedrock API key (bearer token), or <c>null</c>. Treat it as a
    /// secret.</summary>
    /// <seealso cref="BedrockProvider"/>
    public string? ApiKey { get; init; }

    /// <summary>Gets the AWS access key id, or <c>null</c>.</summary>
    /// <seealso cref="BedrockProvider"/>
    public string? AccessKeyId { get; init; }

    /// <summary>Gets the AWS secret access key, or <c>null</c>. Treat it as a secret.</summary>
    /// <seealso cref="BedrockProvider"/>
    public string? SecretAccessKey { get; init; }

    /// <summary>Gets the AWS session token, or <c>null</c>. Treat it as a secret.</summary>
    /// <seealso cref="BedrockProvider"/>
    public string? SessionToken { get; init; }

    /// <summary>Gets the address, or <c>null</c> for the regional default.</summary>
    /// <seealso cref="BedrockProvider"/>
    public Uri? Endpoint { get; init; }

    /// <inheritdoc/>
    public override string Kind => "bedrock";

    private protected override string ModelIdentifier => ModelId;

    private protected override void Validate()
    {
        base.Validate();
        RequireText(ModelId, nameof(ModelId));
        RequireText(Region, nameof(Region));
        RequireAbsolute(Endpoint, nameof(Endpoint));
    }

    private protected override void Register(ProviderFactory factory) =>
        factory.AddBedrock(Name, ModelId, Region, ApiKey, AccessKeyId, SecretAccessKey, SessionToken, Endpoint, capabilities: Capabilities);
}
