using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Syncfusion.AI.Core
{
    /// <summary>
    /// A request to the router to choose a provider.
    /// </summary>
    /// <param name="TenantId">
    /// Tenant making the request.
    /// </param>
    /// <param name="TaskKind">
    /// Kind of work, or <c>null</c>.
    /// </param>
    /// <param name="PolicyTier">
    /// Speed and quality level, or <c>null</c>.
    /// </param>
    /// <param name="PromptTokens">
    /// Estimated prompt tokens.
    /// </param>
    /// <param name="RequiresLocalModel">
    /// <c>true</c> when the request must use a local model.
    /// </param>
    /// <param name="ShouldPreferLocalModel">
    /// <c>true</c> to prefer a local model.
    /// </param>
    /// <param name="EstimatedCostUsd">
    /// Estimated cost in US dollars.
    /// </param>
    /// <param name="IsOffline">
    /// <c>true</c> when the device is offline.
    /// </param>
    /// <param name="UserId">
    /// User making the request, or <c>null</c>.
    /// </param>
    /// <param name="BillingPeriod">
    /// Billing period label, or <c>null</c>.
    /// </param>
    /// <param name="Day">
    /// Day label, or <c>null</c>.
    /// </param>
    /// <param name="NowMs">
    /// Current time in Unix milliseconds, or <c>null</c> to use the system clock.
    /// </param>
    /// <param name="ExcludedProviders">
    /// Providers to skip. Not serialized.
    /// </param>
    /// <param name="InitialFallbackHops">
    /// Fallbacks already used. Not serialized.
    /// </param>
    /// <seealso cref="RouteDecision"/>
    /// <seealso cref="IRouteEngine"/>
    public sealed record RouteRequest(
        string TenantId,
        RouteTaskKind? TaskKind = null,
        RoutePolicyTier? PolicyTier = null,
        int PromptTokens = 0,
        bool RequiresLocalModel = false,
        bool ShouldPreferLocalModel = false,
        decimal EstimatedCostUsd = 0m,
        bool IsOffline = false,
        string? UserId = null,
        string? BillingPeriod = null,
        string? Day = null,
        long? NowMs = null,
        [property: JsonIgnore] IReadOnlySet<string>? ExcludedProviders = null,
        [property: JsonIgnore] int InitialFallbackHops = 0);
}
