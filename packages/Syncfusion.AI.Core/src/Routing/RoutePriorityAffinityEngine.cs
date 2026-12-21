using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// Chooses among model deployments by priority tier, spreads load within a tier by weight, and
/// keeps a session on the same deployment.
/// </summary>
/// <remarks>
/// <para>
/// Only the lowest-numbered tier that still has an available deployment is used. A deployment is
/// unavailable when it
/// is disabled, in cooldown or excluded by the caller. Within the tier, the choice follows the
/// weights.
/// </para>
/// <para>
/// A session that was pinned with <see cref="PinAffinity"/>, or chosen earlier, returns to the same
/// deployment
/// while the pin has not expired, so prompt caches stay warm.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// var router = new RoutePriorityAffinityEngine([
///     new RoutePriorityDeploymentOptions("eu-1", "&lt;model-id&gt;", "azure", Priority: 0,
///         Weight: 3),
///     new RoutePriorityDeploymentOptions("us-1", "&lt;model-id&gt;", "azure", Priority: 1),
/// ]);
/// var pick = router.SelectDeployment("&lt;model-id&gt;", sessionId: "session-42");
/// if (!pick.Succeeded) { /* no deployment available */ }
/// </code>
/// </example>
/// <seealso cref="RouteInProcessEngine"/>
public sealed class RoutePriorityAffinityEngine
{
    /// <summary>
    /// The default cooldown after a failure: 60,000 ms (1 minute).
    /// </summary>
    /// <seealso cref="RoutePriorityAffinityEngine"/>
    public const long DefaultCooldown = 60_000L;
    /// <summary>
    /// The default time a session stays pinned to a deployment: 1,800,000 ms (30 minutes).
    /// </summary>
    /// <seealso cref="RoutePriorityAffinityEngine"/>
    public const long DefaultAffinityTtl = 1_800_000L;

    private readonly List<RoutePriorityDeploymentOptions> _deployments;
    private readonly Dictionary<string, long> _cooldownUntilMs = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (string DeploymentId, long ExpiresAtMs)> _affinityStore = new(StringComparer.Ordinal);
    private readonly object _gate = new();
    private long _roundRobinCounter;
    // The size at which expired pins are next removed; it doubles with the map, so removal costs
    // O(1) per pin on average.
    private int _affinityPruneAt = 1024;

    /// <summary>
    /// The number of pins kept, expired ones included until they are removed. For tests.
    /// </summary>
    internal int AffinityCount
    {
        get { lock (_gate) return _affinityStore.Count; }
    }

    // Keeps a pin. One is kept per session and model, so expired ones are removed as the map grows,
    // or it would grow with every session. Call under _gate.
    private void SetAffinityNoLock(string key, string deploymentId, long expiresAtMs, long nowMs)
    {
        _affinityStore[key] = (deploymentId, expiresAtMs);
        if (_affinityStore.Count < _affinityPruneAt) return;
        foreach (var expired in _affinityStore.Where(pair => pair.Value.ExpiresAtMs <= nowMs).Select(pair => pair.Key).ToList())
            _affinityStore.Remove(expired);
        _affinityPruneAt = Math.Max(1024, _affinityStore.Count * 2);
    }

    /// <summary>
    /// Creates a router.
    /// </summary>
    /// <param name="deployments">
    /// The deployments to choose from.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="deployments"/> is <c>null</c>.
    /// </exception>
    /// <seealso cref="RoutePriorityDeploymentOptions"/>
    public RoutePriorityAffinityEngine(IEnumerable<RoutePriorityDeploymentOptions> deployments)
    {
        ArgumentNullException.ThrowIfNull(deployments);
        _deployments = deployments.ToList();
    }

    /// <summary>
    /// Builds the key a session is pinned under.
    /// </summary>
    /// <param name="sessionId">
    /// The session.
    /// </param>
    /// <param name="modelName">
    /// The model.
    /// </param>
    /// <returns>
    /// A key in the form <c>llm:affinity:session:model</c>.
    /// </returns>
    /// <seealso cref="RoutePriorityAffinityEngine"/>
    internal static string BuildAffinityKey(string sessionId, string modelName) =>
        $"llm:affinity:{sessionId}:{modelName}";

    /// <summary>
    /// Takes a deployment out of rotation for a while after a failure.
    /// </summary>
    /// <param name="deploymentId">
    /// The deployment.
    /// </param>
    /// <param name="statusCode">
    /// The HTTP status of the failure. Only 429, 500, 502, 503, 504 and 529 start a cooldown.
    /// </param>
    /// <param name="nowMs">
    /// Current time in Unix milliseconds, or <c>null</c> to use the system clock.
    /// </param>
    /// <param name="cooldownMs">
    /// How long the cooldown lasts. Defaults to <see cref="DefaultCooldown"/>.
    /// </param>
    /// <seealso cref="RoutePriorityAffinityEngine"/>
    public void MarkCooldown(string deploymentId, int statusCode = 429, long? nowMs = null, long cooldownMs = DefaultCooldown)
    {
        if (statusCode is not (429 or 500 or 502 or 503 or 504 or 529))
            return;
        var current = nowMs ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        lock (_gate)
        {
            _cooldownUntilMs[deploymentId] = current + cooldownMs;
        }
    }

    /// <summary>
    /// Checks whether a deployment is cooling down.
    /// </summary>
    /// <param name="deploymentId">
    /// The deployment.
    /// </param>
    /// <param name="nowMs">
    /// Current time in Unix milliseconds, or <c>null</c> to use the system clock.
    /// </param>
    /// <returns>
    /// <c>true</c> if the cooldown has not ended.
    /// </returns>
    /// <seealso cref="RoutePriorityAffinityEngine"/>
    public bool IsInCooldown(string deploymentId, long? nowMs = null)
    {
        var current = nowMs ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        lock (_gate)
        {
            return _cooldownUntilMs.TryGetValue(deploymentId, out var until) && until > current;
        }
    }

    /// <summary>
    /// Pins a session to a deployment.
    /// </summary>
    /// <param name="sessionId">
    /// The session.
    /// </param>
    /// <param name="modelName">
    /// The model.
    /// </param>
    /// <param name="deploymentId">
    /// The deployment the session should return to.
    /// </param>
    /// <param name="nowMs">
    /// Current time in Unix milliseconds, or <c>null</c> to use the system clock.
    /// </param>
    /// <param name="ttlMs">
    /// How long the pin lasts. Defaults to <see cref="DefaultAffinityTtl"/>.
    /// </param>
    /// <seealso cref="RoutePriorityAffinityEngine"/>
    public void PinAffinity(string sessionId, string modelName, string deploymentId, long? nowMs = null, long ttlMs = DefaultAffinityTtl)
    {
        var current = nowMs ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var key = BuildAffinityKey(sessionId, modelName);
        lock (_gate)
        {
            SetAffinityNoLock(key, deploymentId, current + ttlMs, current);
        }
    }

    /// <summary>
    /// Chooses a deployment for a model.
    /// </summary>
    /// <param name="modelName">
    /// The model to serve. Names are compared without regard to case.
    /// </param>
    /// <param name="sessionId">
    /// The session, or <c>null</c>. When given, the choice is pinned for the session.
    /// </param>
    /// <param name="nowMs">
    /// Current time in Unix milliseconds, or <c>null</c> to use the system clock.
    /// </param>
    /// <param name="randomSampleZeroToOne">
    /// A fixed number from 0 to 1 to use for the weighted choice, or <c>null</c> to rotate in turn.
    /// Used for tests.
    /// </param>
    /// <param name="excludeDeployments">
    /// Deployments to skip, or <c>null</c>.
    /// </param>
    /// <returns>
    /// The result. <see cref="RoutePriorityAffinityResult.IsSuccessful"/> is <c>false</c> if no
    /// deployment is available.
    /// </returns>
    /// <seealso cref="RoutePriorityAffinityEngine"/>
    /// <seealso cref="RoutePriorityAffinityResult"/>
    public RoutePriorityAffinityResult SelectDeployment(
        string modelName,
        string? sessionId = null,
        long? nowMs = null,
        double? randomSampleZeroToOne = null,
        ISet<string>? excludeDeployments = null)
    {
        var current = nowMs ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        lock (_gate)
        {
            var active = _deployments
                .Where(d => d.IsEnabled
                    && string.Equals(d.ModelName, modelName, StringComparison.OrdinalIgnoreCase)
                    && (excludeDeployments is null || !excludeDeployments.Contains(d.DeploymentId))
                    && (!_cooldownUntilMs.TryGetValue(d.DeploymentId, out var until) || until <= current))
                .ToList();

            if (active.Count == 0)
                return new RoutePriorityAffinityResult(false, null, null, null, false, excludeDeployments?.Count ?? 0, null);

            var lowestTier = active.Min(d => d.Priority);
            var tierCandidates = active.Where(d => d.Priority == lowestTier).ToList();
            string? affinityKey = !string.IsNullOrWhiteSpace(sessionId) ? BuildAffinityKey(sessionId!, modelName) : null;

            if (affinityKey is not null
                && _affinityStore.TryGetValue(affinityKey, out var pinned)
                && pinned.ExpiresAtMs > current)
            {
                var match = tierCandidates.FirstOrDefault(d => string.Equals(d.DeploymentId, pinned.DeploymentId, StringComparison.Ordinal));
                if (match is not null)
                {
                    return new RoutePriorityAffinityResult(
                        true,
                        match.DeploymentId,
                        match.Provider,
                        lowestTier,
                        true,
                        excludeDeployments?.Count ?? 0,
                        affinityKey);
                }
            }

            var totalWeight = tierCandidates.Sum(d => Math.Max(1, d.Weight));
            long draw;
            if (randomSampleZeroToOne.HasValue)
            {
                var clamped = Math.Clamp(randomSampleZeroToOne.Value, 0.0, 0.999999999);
                draw = (long)Math.Floor(clamped * totalWeight);
            }
            else
            {
                draw = _roundRobinCounter % totalWeight;
                _roundRobinCounter++;
            }

            long cumulative = 0;
            RoutePriorityDeploymentOptions selected = tierCandidates[^1];
            foreach (var candidate in tierCandidates)
            {
                cumulative += Math.Max(1, candidate.Weight);
                if (draw < cumulative)
                {
                    selected = candidate;
                    break;
                }
            }

            if (affinityKey is not null)
            {
                SetAffinityNoLock(affinityKey, selected.DeploymentId, current + DefaultAffinityTtl, current);
            }

            return new RoutePriorityAffinityResult(
                true,
                selected.DeploymentId,
                selected.Provider,
                lowestTier,
                false,
                excludeDeployments?.Count ?? 0,
                affinityKey);
        }
    }
}
