using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// In-process router: quota check, then the sensitive-to-local filter, then the
/// primary and fallback chain.
/// It does no network I/O; it decides which provider a turn goes to and records the failover hops.
/// </summary>
/// <seealso cref="IRouteEngine"/>
public sealed class RouteInProcessEngine : IRouteEngine
{
    /// <summary>
    /// The default upper limit for a provider's <c>Retry-After</c> value: 300 seconds.
    /// </summary>
    /// <seealso cref="RouteInProcessEngine"/>
    public const int DefaultMaxRetryAfter = 300;

    private readonly IReadOnlyList<RouteProvider> _providers;
    private readonly Dictionary<string, RouteTenantBudget> _budgets;
    private readonly Dictionary<string, List<(string Key, RouteTenantBudget Budget)>> _reservations = new(StringComparer.Ordinal);
    private readonly object _budgetGate = new();
    private readonly RouteMemoryCircuitBreaker? _circuitBreaker;
    private readonly RoutePriorityAffinityEngine? _priorityAffinityRouter;
    private readonly List<RouteHopEvent> _lastHopEvents = [];
    private readonly Dictionary<string, RouteLatencyRecord> _latencyByProvider = new(StringComparer.Ordinal);
    private readonly Dictionary<string, IReadOnlyList<RouteTrafficVariant>> _procedureSplits = new(StringComparer.Ordinal);
    // Guards the latency averages and the procedure splits: hosts record latency from concurrent
    // requests on one shared engine.
    private readonly object _statsGate = new();

    /// <summary>
    /// Creates a router.
    /// </summary>
    /// <param name="providers">
    /// The providers the router can choose from, in order of preference.
    /// </param>
    /// <param name="budgets">
    /// Tenant budgets to enforce, or <c>null</c> for no limits.
    /// </param>
    /// <param name="circuitBreaker">
    /// Takes failing providers out of rotation, or <c>null</c> to keep them in.
    /// </param>
    /// <param name="priorityAffinityRouter">
    /// Chooses among deployments by priority with cooldowns, or <c>null</c>.
    /// </param>
    /// <param name="maxRetryAfterSeconds">
    /// Upper limit for a provider's <c>Retry-After</c> value. The minimum is 1.
    /// </param>
    /// <param name="cooldownScope">
    /// <see cref="RouteCooldownScope.Tenant"/> (the default) applies a rate-limit cooldown only to
    /// the tenant that hit it when the request has a tenant id; a request without one stays global.
    /// <see cref="RouteCooldownScope.Global"/> keeps the cooldown global.
    /// </param>
    /// <seealso cref="RouteProvider"/>
    /// <seealso cref="RouteTenantBudget"/>
    /// <seealso cref="RouteMemoryCircuitBreaker"/>
    public RouteInProcessEngine(
        IEnumerable<RouteProvider> providers,
        IEnumerable<RouteTenantBudget>? budgets = null,
        RouteMemoryCircuitBreaker? circuitBreaker = null,
        RoutePriorityAffinityEngine? priorityAffinityRouter = null,
        int maxRetryAfterSeconds = DefaultMaxRetryAfter,
        RouteCooldownScope cooldownScope = RouteCooldownScope.Tenant)
    {
        _providers = providers.ToList();
        _circuitBreaker = circuitBreaker;
        _priorityAffinityRouter = priorityAffinityRouter;
        MaxRetryAfter = Math.Max(1, maxRetryAfterSeconds);
        IsCooldownScopedByTenant = cooldownScope == RouteCooldownScope.Tenant;
        _budgets = new Dictionary<string, RouteTenantBudget>(StringComparer.Ordinal);
        foreach (var b in budgets ?? [])
        {
            _budgets[BuildBudgetKey(b.TenantId, b.BillingPeriod, b.UserId, b.Day)] = b;
        }
    }

    /// <summary>
    /// Gets the providers the router can choose from.
    /// </summary>
    /// <seealso cref="RouteInProcessEngine"/>
    /// <seealso cref="RouteProvider"/>
    public IReadOnlyList<RouteProvider> Providers => _providers;
    /// <summary>
    /// Gets the circuit breaker, or <c>null</c> when none is used.
    /// </summary>
    /// <seealso cref="RouteInProcessEngine"/>
    /// <seealso cref="RouteMemoryCircuitBreaker"/>
    public RouteMemoryCircuitBreaker? CircuitBreaker => _circuitBreaker;
    /// <summary>
    /// Gets the priority and affinity router, or <c>null</c> when none is used.
    /// </summary>
    /// <seealso cref="RouteInProcessEngine"/>
    /// <seealso cref="RoutePriorityAffinityEngine"/>
    public RoutePriorityAffinityEngine? PriorityAffinityRouter => _priorityAffinityRouter;
    /// <summary>
    /// Gets the upper limit, in seconds, applied to a provider's <c>Retry-After</c> value.
    /// </summary>
    /// <seealso cref="RouteInProcessEngine"/>
    public int MaxRetryAfter { get; }
    /// <summary>
    /// Gets whether a rate-limit cooldown applies only to the tenant that hit it.
    /// </summary>
    /// <seealso cref="RouteInProcessEngine"/>
    public bool IsCooldownScopedByTenant { get; }
    /// <summary>
    /// Gets the most recent wait time, in milliseconds, that a provider asked for, or <c>null</c>.
    /// </summary>
    /// <seealso cref="RouteInProcessEngine"/>
    public long? LastRetryAfter { get; private set; }
    /// <summary>
    /// Gets the provider failures recorded since the last reset, as provider, error class, retry
    /// delay and HTTP status.
    /// </summary>
    /// <seealso cref="RouteInProcessEngine"/>
    /// <seealso cref="RouteHopEvent"/>
    public IReadOnlyList<RouteHopEvent> LastHopEvents
    {
        get
        {
            lock (_budgetGate)
            {
                return _lastHopEvents.ToList();
            }
        }
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Also clears <see cref="LastRetryAfter"/>.
    /// </remarks>
    public void ResetHopEvents()
    {
        lock (_budgetGate)
        {
            _lastHopEvents.Clear();
            LastRetryAfter = null;
        }
    }

    /// <inheritdoc/>
    /// <remarks>
    /// A failure with a <c>Retry-After</c> value starts a cooldown for that long, capped by
    /// <see cref="MaxRetryAfter"/>.
    /// Without one, the default cooldown is used. A success clears the provider's failure count.
    /// </remarks>
    public void RecordProviderOutcome(
        string providerId,
        RouteOutcome outcome,
        RouteFailure? failure = null,
        string? tenantId = null,
        long? nowMs = null)
    {
        if (string.IsNullOrWhiteSpace(providerId))
            return;

        var success = outcome == RouteOutcome.Succeeded;
        var tripsCircuitBreaker = outcome != RouteOutcome.FailedWithoutBreakerTrip;
        var errorClass = failure?.ErrorClass;
        var statusCode = failure?.StatusCode;
        var retryAfterSeconds = failure?.RetryAfterSeconds;

        lock (_budgetGate)
        {
            var isTenantScopedRateLimit = !success
                && IsCooldownScopedByTenant
                && !string.IsNullOrWhiteSpace(tenantId)
                && (statusCode == 429 || string.Equals(errorClass, "RateLimited", StringComparison.OrdinalIgnoreCase));
            var breakerKey = isTenantScopedRateLimit ? $"{tenantId}:{providerId}" : providerId;

            if (success)
            {
                _circuitBreaker?.Record(providerId, RouteOutcome.Succeeded, nowMs);
                if (IsCooldownScopedByTenant && !string.IsNullOrWhiteSpace(tenantId))
                    _circuitBreaker?.Record($"{tenantId}:{providerId}", RouteOutcome.Succeeded, nowMs);
                return;
            }

            int? cappedRetryAfter = retryAfterSeconds is > 0
                ? Math.Min(Math.Max(1, retryAfterSeconds.Value), MaxRetryAfter)
                : null;
            if (cappedRetryAfter.HasValue)
            {
                LastRetryAfter = cappedRetryAfter.Value * 1000L;
            }

            _lastHopEvents.Add(new RouteHopEvent(
                providerId,
                string.IsNullOrWhiteSpace(errorClass) ? "ModelError" : errorClass!,
                cappedRetryAfter,
                statusCode));

            _circuitBreaker?.Record(breakerKey, outcome, nowMs);
            if (tripsCircuitBreaker && _priorityAffinityRouter is not null)
            {
                var cooldownMs = cappedRetryAfter.HasValue
                    ? cappedRetryAfter.Value * 1000L
                    : RoutePriorityAffinityEngine.DefaultCooldown;
                _priorityAffinityRouter.MarkCooldown(
                    breakerKey,
                    statusCode ?? 503,
                    nowMs: nowMs,
                    cooldownMs: cooldownMs);
            }
        }
    }

    /// <summary>
    /// Builds the key a budget is stored under.
    /// </summary>
    /// <param name="tenantId">
    /// Tenant identifier.
    /// </param>
    /// <param name="billingPeriod">
    /// Billing period, or <c>null</c>.
    /// </param>
    /// <param name="userId">
    /// User identifier, or <c>null</c>.
    /// </param>
    /// <param name="day">
    /// Day, or <c>null</c>.
    /// </param>
    /// <returns>
    /// <c>user:tenant:user:day</c> when both user and day are given, <c>period:tenant:period</c>
    /// when a period is given,
    /// otherwise the tenant identifier.
    /// </returns>
    /// <seealso cref="RouteInProcessEngine"/>
    internal static string BuildBudgetKey(string tenantId, string? billingPeriod = null, string? userId = null, string? day = null)
    {
        if (!string.IsNullOrEmpty(userId) && !string.IsNullOrEmpty(day))
            return $"user:{tenantId}:{userId}:{day}";
        if (!string.IsNullOrEmpty(billingPeriod))
            return $"period:{tenantId}:{billingPeriod}";
        return tenantId;
    }

    /// <summary>
    /// Adds a budget, or replaces the one with the same key.
    /// </summary>
    /// <param name="budget">
    /// The budget to register.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="budget"/> is <c>null</c>.
    /// </exception>
    /// <seealso cref="RouteInProcessEngine"/>
    /// <seealso cref="RouteTenantBudget"/>
    public void RegisterBudget(RouteTenantBudget budget)
    {
        ArgumentNullException.ThrowIfNull(budget);
        lock (_budgetGate)
        {
            _budgets[BuildBudgetKey(budget.TenantId, budget.BillingPeriod, budget.UserId, budget.Day)] = budget;
        }
    }

    /// <summary>
    /// Removes expired reservations from every budget.
    /// </summary>
    /// <param name="nowMs">
    /// Current time in Unix milliseconds, or <c>null</c> to use the system clock.
    /// </param>
    /// <returns>
    /// The number of reservations removed.
    /// </returns>
    /// <seealso cref="RouteInProcessEngine"/>
    internal int SweepExpiredReservations(long? nowMs = null)
    {
        var currentMs = nowMs ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        lock (_budgetGate)
        {
            var ordered = _budgets
                .OrderBy(kvp => kvp.Key, StringComparer.Ordinal)
                .Select(kvp => kvp.Value)
                .Distinct()
                .ToList();
            return ExecuteUnderOrderedBudgetLocks(ordered, () =>
            {
                var swept = 0;
                foreach (var b in ordered)
                {
                    swept += b.SweepExpiredReservations(currentMs);
                }
                return swept;
            });
        }
    }

    /// <inheritdoc/>
    public void SettleReservation(string? reservationId, int? actualTokens = null, decimal? actualCostUsd = null)
    {
        if (string.IsNullOrWhiteSpace(reservationId))
            return;
        lock (_budgetGate)
        {
            if (!_reservations.Remove(reservationId, out var matched))
                return;
            var distinctBudgets = matched
                .OrderBy(m => m.Key, StringComparer.Ordinal)
                .Select(m => m.Budget)
                .Distinct()
                .ToList();
            ExecuteUnderOrderedBudgetLocks(distinctBudgets, () =>
            {
                foreach (var budget in distinctBudgets)
                {
                    budget.Settle(reservationId, actualTokens, actualCostUsd);
                }
                return 0;
            });
        }
    }

    /// <inheritdoc/>
    public void ReleaseReservation(string? reservationId)
    {
        if (string.IsNullOrWhiteSpace(reservationId))
            return;
        lock (_budgetGate)
        {
            if (!_reservations.Remove(reservationId, out var matched))
                return;
            var distinctBudgets = matched
                .OrderBy(m => m.Key, StringComparer.Ordinal)
                .Select(m => m.Budget)
                .Distinct()
                .ToList();
            ExecuteUnderOrderedBudgetLocks(distinctBudgets, () =>
            {
                foreach (var budget in distinctBudgets)
                {
                    budget.Release(reservationId);
                }
                return 0;
            });
        }
    }

    private static T ExecuteUnderOrderedBudgetLocks<T>(IReadOnlyList<RouteTenantBudget> orderedBudgets, Func<T> action, int index = 0)
    {
        if (index >= orderedBudgets.Count)
            return action();
        lock (orderedBudgets[index].SyncRoot)
        {
            return ExecuteUnderOrderedBudgetLocks(orderedBudgets, action, index + 1);
        }
    }

    /// <summary>
    /// Records how long a provider call took, to keep a moving average of its latency.
    /// </summary>
    /// <param name="providerId">
    /// The provider.
    /// </param>
    /// <param name="elapsedMs">
    /// The call duration in milliseconds.
    /// </param>
    /// <seealso cref="RouteInProcessEngine"/>
    public void RecordProviderLatency(string providerId, double elapsedMs)
    {
        lock (_statsGate)
        {
            if (!_latencyByProvider.TryGetValue(providerId, out var ewma))
            {
                ewma = new RouteLatencyRecord();
                _latencyByProvider[providerId] = ewma;
            }
            ewma.Observe(elapsedMs);
        }
    }

    /// <summary>
    /// Gets the moving average of a provider's latency.
    /// </summary>
    /// <param name="providerId">
    /// The provider.
    /// </param>
    /// <returns>
    /// The average in milliseconds, or <c>null</c> if no call was recorded.
    /// </returns>
    /// <seealso cref="RouteInProcessEngine"/>
    public double? GetProviderLatencyEwma(string providerId)
    {
        lock (_statsGate)
        {
            return _latencyByProvider.TryGetValue(providerId, out var ewma) ? ewma.Value : null;
        }
    }

    /// <summary>
    /// Routes a procedure to an A/B variant with a deterministic traffic split.
    /// </summary>
    /// <param name="procedureId">
    /// The procedure. It must not be empty.
    /// </param>
    /// <param name="variants">
    /// Each version with its weight. Weights of 0 or less are dropped; at least one weight must be
    /// positive.
    /// </param>
    /// <seealso cref="RouteInProcessEngine"/>
    /// <seealso cref="RouteTrafficVariant"/>
    public void RegisterProcedureTrafficSplit(string procedureId, IEnumerable<RouteTrafficVariant> variants)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(procedureId);
        ArgumentNullException.ThrowIfNull(variants);
        var list = variants.Where(v => v.Weight > 0).ToList();
        if (list.Count == 0)
            throw new ArgumentException("At least one procedure variant with Weight > 0 is required.", nameof(variants));
        lock (_statsGate)
        {
            _procedureSplits[procedureId] = list;
        }
    }

    /// <summary>
    /// Chooses a version of a procedure for a request, according to the registered traffic split.
    /// </summary>
    /// <param name="procedureId">
    /// The procedure.
    /// </param>
    /// <param name="routingKey">
    /// A stable key, such as a user or session identifier. The same key always gets the same
    /// version.
    /// </param>
    /// <returns>
    /// The chosen version, or <c>1.0.0</c> when no split is registered.
    /// </returns>
    /// <seealso cref="RouteInProcessEngine"/>
    public string SelectProcedureVariant(string procedureId, string routingKey)
    {
        IReadOnlyList<RouteTrafficVariant>? variants;
        lock (_statsGate)
        {
            _procedureSplits.TryGetValue(procedureId, out variants);
        }
        if (variants is null || variants.Count == 0)
            return "1.0.0";
        var totalWeight = variants.Sum(v => v.Weight);
        var hashBytes = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes($"{procedureId}:{routingKey}"));
        var bucket = (int)(BitConverter.ToUInt32(hashBytes, 0) % (uint)totalWeight);
        var cumulative = 0;
        foreach (var (version, weight) in variants)
        {
            cumulative += weight;
            if (bucket < cumulative)
                return version;
        }
        return variants[^1].Version;
    }

    /// <summary>
    /// Gets the default policy tier for a kind of task.
    /// </summary>
    /// <param name="kind">
    /// The task kind.
    /// </param>
    /// <returns>
    /// <see cref="RoutePolicyTier.Fast"/> for summarize, rewrite and autocomplete;
    /// <see cref="RoutePolicyTier.Reasoning"/> for tool planning and code or formula; otherwise
    /// <see cref="RoutePolicyTier.Balanced"/>.
    /// </returns>
    /// <seealso cref="RouteInProcessEngine"/>
    /// <seealso cref="RoutePolicyTier"/>
    /// <seealso cref="RouteTaskKind"/>
    public static RoutePolicyTier GetTier(RouteTaskKind kind) => kind switch
    {
        RouteTaskKind.Summarize or RouteTaskKind.Rewrite or RouteTaskKind.Autocomplete => RoutePolicyTier.Fast,
        RouteTaskKind.ToolPlanning or RouteTaskKind.CodeOrFormula => RoutePolicyTier.Reasoning,
        _ => RoutePolicyTier.Balanced,
    };

    /// <summary>
    /// Checks whether a task kind is light enough for a fast, low-cost model.
    /// </summary>
    /// <param name="kind">
    /// The task kind.
    /// </param>
    /// <returns>
    /// <c>true</c> for summarize, rewrite and autocomplete.
    /// </returns>
    /// <seealso cref="RouteInProcessEngine"/>
    /// <seealso cref="RouteTaskKind"/>
    public static bool IsLightweightTask(RouteTaskKind kind) =>
        kind is RouteTaskKind.Summarize or RouteTaskKind.Rewrite or RouteTaskKind.Autocomplete;

    /// <inheritdoc/>
    /// <remarks>
    /// <list type="number">
    /// <item><description>Checks the tenant's budgets. If a request does not fit, it is refused
    /// with <see cref="RouteFailureKind.QuotaExceeded"/>.</description></item>
    /// <item><description>Keeps providers that are healthy, not cooling down, allowed for the tier
    /// and task, and local when the request requires it.</description></item>
    /// <item><description>Takes the first of those providers that is not failing, counts each
    /// skipped provider as a fallback hop, and reserves the budget.</description></item>
    /// </list>
    /// If none is left, the request is refused with <see cref="RouteFailureKind.PolicyBlocked"/>.
    /// The router does not call any network.
    /// </remarks>
    public RouteDecision Route(RouteRequest request)
    {
        var kind = request.TaskKind ?? RouteTaskKind.Chat;
        var tier = request.PolicyTier ?? GetTier(kind);
        var localOnly = request.RequiresLocalModel || request.ShouldPreferLocalModel || request.IsOffline;
        var reason = request.IsOffline ? "offline-to-local" : localOnly ? "sensitive-to-local" : "policy";
        var effectiveNowMs = request.NowMs ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        lock (_budgetGate)
        {
            // 1. Quota gate: resolve flat tenant budget, (TenantId, BillingPeriod), and
            // (TenantId, UserId, Day) in canonical key order.
            var matchedEntries = new List<(string Key, RouteTenantBudget Budget)>(3);
            if (_budgets.TryGetValue(request.TenantId, out var flatBudget))
                matchedEntries.Add((request.TenantId, flatBudget));
            if (!string.IsNullOrEmpty(request.BillingPeriod))
            {
                var periodKey = BuildBudgetKey(request.TenantId, billingPeriod: request.BillingPeriod);
                if (_budgets.TryGetValue(periodKey, out var periodBudget))
                    matchedEntries.Add((periodKey, periodBudget));
            }
            if (!string.IsNullOrEmpty(request.UserId) && !string.IsNullOrEmpty(request.Day))
            {
                var userDayKey = BuildBudgetKey(request.TenantId, userId: request.UserId, day: request.Day);
                if (_budgets.TryGetValue(userDayKey, out var userDayBudget))
                    matchedEntries.Add((userDayKey, userDayBudget));
            }

            matchedEntries.Sort((a, b) => StringComparer.Ordinal.Compare(a.Key, b.Key));
            var orderedBudgets = matchedEntries.Select(m => m.Budget).Distinct().ToList();

            return ExecuteUnderOrderedBudgetLocks(orderedBudgets, () =>
            {
                foreach (var budget in orderedBudgets)
                {
                    if (!budget.CanReserve(request.PromptTokens, request.EstimatedCostUsd, effectiveNowMs))
                        return new RouteDecision(false, RouteFailureKind.QuotaExceeded, null, 0, tier, localOnly, "quota");
                }

                // 2. Sensitivity and offline gate: never offer a cloud endpoint
                // to a turn that must stay local.
                bool IsProviderCoolingDownOrOpen(string providerId)
                {
                    if (_circuitBreaker is not null)
                    {
                        if (_circuitBreaker.GetState(providerId, request.NowMs) == RouteCircuitState.Open)
                            return true;
                        if (IsCooldownScopedByTenant
                            && !string.IsNullOrWhiteSpace(request.TenantId)
                            && _circuitBreaker.GetState($"{request.TenantId}:{providerId}", request.NowMs) == RouteCircuitState.Open)
                        {
                            return true;
                        }
                    }
                    if (_priorityAffinityRouter is not null)
                    {
                        if (_priorityAffinityRouter.IsInCooldown(providerId, request.NowMs))
                            return true;
                        if (IsCooldownScopedByTenant
                            && !string.IsNullOrWhiteSpace(request.TenantId)
                            && _priorityAffinityRouter.IsInCooldown($"{request.TenantId}:{providerId}", request.NowMs))
                        {
                            return true;
                        }
                    }
                    return false;
                }

                var eligible = _providers.Where(p =>
                    p.IsHealthy
                    && !IsProviderCoolingDownOrOpen(p.ProviderId)
                    && (!localOnly || p.IsLocalOrOnPrem)
                    && (p.Tiers is not { Count: > 0 } || p.Tiers.Contains(tier))
                    && (p.TaskKinds is not { Count: > 0 } || p.TaskKinds.Contains(kind))).ToList();
                if (eligible.Count == 0)
                    return new RouteDecision(false, RouteFailureKind.PolicyBlocked, null, Math.Max(0, request.InitialFallbackHops), tier, localOnly, reason);

                // 3. Primary plus fallback chain: a provider that fails with 429, 5xx or
                // timeout hands over to the next.
                var hops = Math.Max(0, request.InitialFallbackHops);
                foreach (var provider in eligible)
                {
                    if (request.ExcludedProviders is not null && request.ExcludedProviders.Contains(provider.ProviderId))
                        continue;

                    if (provider.SimulatedFailure != RouteProviderFailureKind.None)
                    {
                        _circuitBreaker?.Record(provider.ProviderId, RouteOutcome.Failed, request.NowMs);
                        hops++;
                        continue;
                    }
                    _circuitBreaker?.Record(provider.ProviderId, RouteOutcome.Succeeded, request.NowMs);
                    string? reservationId = null;
                    if (orderedBudgets.Count > 0)
                    {
                        reservationId = Guid.NewGuid().ToString("n");
                        foreach (var budget in orderedBudgets)
                        {
                            budget.TryReserve(request.PromptTokens, request.EstimatedCostUsd, out _, reservationId, effectiveNowMs);
                        }
                        _reservations[reservationId] = matchedEntries;
                    }
                    return new RouteDecision(true, RouteFailureKind.None, provider, hops, tier, localOnly, reason, reservationId)
                    {
                        ReleaseCallback = reservationId is not null ? () => ReleaseReservation(reservationId) : null,
                    };
                }
                return new RouteDecision(false, RouteFailureKind.PolicyBlocked, null, hops, tier, localOnly, "all-providers-failed");
            });
        }
    }
}
