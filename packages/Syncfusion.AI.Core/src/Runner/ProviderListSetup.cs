using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// What provider-list mode of <see cref="SfRunner"/> gives the runner: the copied providers by
/// name, an internal route engine whose
/// provider order is the failover order, and resolvers that find the model of a candidate by name.
/// </summary>
internal sealed class ProviderListSetup
{
    private ProviderListSetup(
        IReadOnlyDictionary<string, IAIProvider> byName,
        RouteInProcessEngine router,
        RouteOptions routing,
        Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, Task<ModelTurn>> model,
        Func<string?, Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, Task<ModelTurn>>?> modelResolver,
        Func<string?, Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, IAsyncEnumerable<ModelChunk>>?> streamingModelResolver)
    {
        ByName = byName;
        Router = router;
        Routing = routing;
        Model = model;
        ModelResolver = modelResolver;
        StreamingModelResolver = streamingModelResolver;
    }

    /// <summary>The copied providers by name (case-sensitive).</summary>
    public IReadOnlyDictionary<string, IAIProvider> ByName { get; }

    /// <summary>The internal engine. Its provider order is the failover order.</summary>
    public RouteInProcessEngine Router { get; }

    /// <summary>The routing options with a copied <see cref="RouteOptions.Order"/>.</summary>
    public RouteOptions Routing { get; }

    /// <summary>
    /// The name of the first candidate, recorded on spans before a route is bound.
    /// </summary>
    public string DefaultProvider { get; private init; } = "";

    /// <summary>The model ID of the first candidate.</summary>
    public string DefaultModelId { get; private init; } = "";

    /// <summary>
    /// The model of the first candidate. The runner needs one before a route is bound.
    /// </summary>
    public Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, Task<ModelTurn>> Model { get; }

    /// <summary>Finds the model of a candidate by its name.</summary>
    public Func<string?, Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, Task<ModelTurn>>?> ModelResolver { get; }

    /// <summary>
    /// Finds the streaming model of a candidate by its name, or <c>null</c> when it cannot stream.
    /// </summary>
    public Func<string?, Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, IAsyncEnumerable<ModelChunk>>?> StreamingModelResolver { get; }

    private static AIException Invalid(string message) => new(message, AIErrorCodes.RunnerProviderConfigInvalid);

    private static void CheckNames(string option, IEnumerable<string?> names)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var name in names)
        {
            if (string.IsNullOrWhiteSpace(name)) throw Invalid($"{option} contains a blank provider name.");
            if (!seen.Add(name)) throw Invalid($"{option} lists the provider name '{name}' more than once.");
        }
    }

    /// <summary>
    /// Validates the configuration and builds the setup. Throws
    /// <c>runner.provider_config_invalid</c> for a bad configuration.
    /// </summary>
    /// <param name="providers">The providers.</param>
    /// <param name="defaultProviderName">
    /// The provider to call when there is no order, or <c>null</c>.
    /// </param>
    /// <param name="routing">The routing options, or <c>null</c>.</param>
    /// <param name="hasCustomRouter">
    /// <c>true</c> when the host gave its own route engine, which may choose any listed provider.
    /// </param>
    /// <returns>The setup.</returns>
    public static ProviderListSetup Create(IReadOnlyList<IAIProvider> providers, string? defaultProviderName, RouteOptions? routing, bool hasCustomRouter = false)
    {
        ArgumentNullException.ThrowIfNull(providers);
        routing ??= new RouteOptions();
        if (!hasCustomRouter && routing.TaskKind is not null) throw Invalid("routing.TaskKind is not supported with providers.");
        if (!hasCustomRouter && routing.PolicyTier is not null) throw Invalid("routing.PolicyTier is not supported with providers.");
        if (providers.Count == 0) throw Invalid("providers is empty.");
        var copy = providers.ToList();
        CheckNames("providers", copy.Select(p => p?.Name));
        var byName = copy.ToDictionary(p => p.Name, StringComparer.Ordinal);
        var order = routing.Order?.ToList();
        List<string> candidates;
        if (order is not null)
        {
            if (order.Count == 0) throw Invalid("routing.Order is empty.");
            CheckNames("routing.Order", order);
            foreach (var name in order)
                if (!byName.ContainsKey(name)) throw Invalid($"routing.Order names the unknown provider '{name}'.");
            if (defaultProviderName is not null && !byName.ContainsKey(defaultProviderName))
                throw Invalid($"defaultProviderName names the unknown provider '{defaultProviderName}'.");
            candidates = order;
        }
        else if (defaultProviderName is not null)
        {
            if (!byName.ContainsKey(defaultProviderName)) throw Invalid($"defaultProviderName names the unknown provider '{defaultProviderName}'.");
            candidates = [defaultProviderName];
        }
        else if (copy.Count == 1)
        {
            candidates = [copy[0].Name];
        }
        else if (hasCustomRouter)
        {
            candidates = copy.Select(p => p.Name).ToList();
        }
        else
        {
            throw Invalid("providers has several entries; set defaultProviderName or routing.Order.");
        }

        var routeProviders = candidates.Select(name => new RouteProvider(name, byName[name].ModelId, byName[name].IsLocalOrOnPrem)).ToList();
        var engine = new RouteInProcessEngine(routeProviders, circuitBreaker: new RouteMemoryCircuitBreaker());
        var first = byName[candidates[0]];
        return new ProviderListSetup(
            byName,
            engine,
            routing with { Order = order },
            ProviderFunctions.CompleteOf(first),
            name => name is not null && candidates.Contains(name) ? ProviderFunctions.CompleteOf(byName[name]) : null,
            name => name is not null && candidates.Contains(name) ? ProviderFunctions.StreamOf(byName[name]) : null)
        {
            DefaultProvider = first.Name,
            DefaultModelId = first.ModelId,
        };
    }
}
