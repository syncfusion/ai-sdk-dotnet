// Directly constructible providers. Each class builds its client on first use with the same
// internal
// factory the registry uses (its Add… methods), so the wire request is the same as before.

using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Providers;

/// <summary>
/// The shared base of the built-in provider classes. Set the properties in an object initializer;
/// the client is built once, on the first call.
/// </summary>
/// 
/// <seealso cref="ModelCapabilities"/>
public abstract class BuiltInAIProvider : IStreamingAIProvider
{
    private readonly object _buildLock = new();
    private ProviderRecord? _record;

    /// <summary>
    /// Gets the name your application gives this instance. <c>SfRunner</c> looks it up and routes
    /// by
    /// it. It is unique per runner and case-sensitive.
    /// </summary>
    /// <seealso cref="BuiltInAIProvider"/>
    public required string Name { get; init; }

    /// <summary>
    /// Gets the HTTP client for requests, which also carries custom headers and a message handler,
    /// or
    /// <c>null</c> for a shared one.
    /// </summary>
    /// <seealso cref="BuiltInAIProvider"/>
    public HttpClient? HttpClient { get; init; }

    /// <summary>
    /// Gets whether the model runs on your own machine or network, or <c>null</c> for the class
    /// default.
    /// </summary>
    /// <seealso cref="BuiltInAIProvider"/>
    public bool? IsLocalOrOnPrem { get; init; }

    /// <summary>Gets what the model can do, or <c>null</c> for the class defaults.</summary>
    /// <seealso cref="BuiltInAIProvider"/>
    public ModelCapabilities? Capabilities { get; init; }

    /// <inheritdoc/>
    public abstract string Kind { get; }

    /// <summary>Gets the model id the runner and the run record report.</summary>
    private protected abstract string ModelIdentifier { get; }

    string IAIProvider.ModelId => ModelIdentifier;

    bool IAIProvider.IsLocalOrOnPrem => IsLocalOrOnPrem ?? Record.IsLocalOrOnPremises;

    private ProviderRecord Record
    {
        get
        {
            lock (_buildLock)
            {
                // A failed build is not cached: the next call validates and builds again.
                return _record ??= Build();
            }
        }
    }

    /// <summary>Checks the settings the <c>required</c> keyword cannot, before the client is
    /// built.</summary>
    private protected virtual void Validate()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(Name, nameof(Name));
    }

    /// <summary>Registers this provider's settings in the internal factory under
    /// <see cref="Name"/>.</summary>
    private protected abstract void Register(ProviderFactory factory);

    private protected static void RequireText(string? value, string name) =>
        ArgumentException.ThrowIfNullOrWhiteSpace(value, name);

    private protected static void RequireAbsolute(Uri? endpoint, string name)
    {
        if (endpoint is not null && !endpoint.IsAbsoluteUri)
            throw new ArgumentException("The endpoint must be an absolute address.", name);
    }

    private ProviderRecord Build()
    {
        Validate();
        var factory = new ProviderFactory { HttpClient = HttpClient };
        Register(factory);
        var built = factory.Providers[Name];
        return IsLocalOrOnPrem is { } local ? built with { IsLocalOrOnPremises = local } : built;
    }

    /// <inheritdoc/>
    public Task<ModelTurn> CompleteAsync(IReadOnlyList<RunMessage> messages, IReadOnlyList<ToolDeclaration> tools, CancellationToken cancellationToken) =>
        Record.ModelCallback!(messages, tools, cancellationToken);

    /// <inheritdoc/>
    public IAsyncEnumerable<ModelChunk> StreamAsync(IReadOnlyList<RunMessage> messages, IReadOnlyList<ToolDeclaration> tools, CancellationToken cancellationToken) =>
        Record.StreamingModelCallback!(messages, tools, cancellationToken);
}
