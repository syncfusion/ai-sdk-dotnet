namespace Syncfusion.AI.Providers;

/// <summary>
/// The Azure OpenAI provider, built directly. <c>Name</c>, <c>Endpoint</c> and
/// <c>DeploymentName</c> are <c>required</c>. Set exactly one of <c>ApiKey</c> and
/// <c>AccessTokenProvider</c>.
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
/// var provider = new AzureOpenAIProvider
/// {
///     Name = "azure",
///     Endpoint = new UriBuilder("https", "res.openai.azure.com").Uri,
///     DeploymentName = "chat",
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
public sealed class AzureOpenAIProvider : BuiltInAIProvider
{
    /// <summary>Gets the Azure OpenAI resource address.</summary>
    /// <seealso cref="AzureOpenAIProvider"/>
    public required Uri Endpoint { get; init; }

    /// <summary>Gets the deployment name.</summary>
    /// <seealso cref="AzureOpenAIProvider"/>
    public required string DeploymentName { get; init; }

    /// <summary>Gets the API key, or <c>null</c> when <see cref="AccessTokenProvider"/> is set.
    /// Treat it as a secret.</summary>
    /// <seealso cref="AzureOpenAIProvider"/>
    public string? ApiKey { get; init; }

    /// <summary>Gets a function that returns a Microsoft Entra access token, or <c>null</c> when
    /// <see cref="ApiKey"/> is set.</summary>
    /// <seealso cref="AzureOpenAIProvider"/>
    public Func<CancellationToken, Task<string>>? AccessTokenProvider { get; init; }

    /// <summary>Gets the <c>api-version</c> query value, or <c>null</c> for
    /// <c>2024-10-21</c>.</summary>
    /// <seealso cref="AzureOpenAIProvider"/>
    public string? ApiVersion { get; init; }

    /// <summary>Gets the sampling temperature, or <c>null</c>.</summary>
    /// <seealso cref="AzureOpenAIProvider"/>
    public double? Temperature { get; init; }

    /// <summary>Gets the sampling seed, or <c>null</c>.</summary>
    /// <seealso cref="AzureOpenAIProvider"/>
    public int? Seed { get; init; }

    /// <inheritdoc/>
    public override string Kind => "azure";

    /// <summary>Gets the model id, which is the <see cref="DeploymentName"/>.</summary>
    /// <seealso cref="AzureOpenAIProvider"/>
    public string ModelId => DeploymentName;

    private protected override string ModelIdentifier => DeploymentName;

    private protected override void Validate()
    {
        base.Validate();
        RequireText(DeploymentName, nameof(DeploymentName));
        ArgumentNullException.ThrowIfNull(Endpoint);
        RequireAbsolute(Endpoint, nameof(Endpoint));
        if (string.IsNullOrWhiteSpace(ApiKey) == (AccessTokenProvider is null))
            throw new ArgumentException("Set exactly one of ApiKey and AccessTokenProvider.", nameof(ApiKey));
    }

    private protected override void Register(ProviderFactory factory) =>
        factory.AddAzureOpenAI(Name, Endpoint, DeploymentName, ApiKey, AccessTokenProvider, apiVersion: ApiVersion, temperature: Temperature, seed: Seed, capabilities: Capabilities);
}
