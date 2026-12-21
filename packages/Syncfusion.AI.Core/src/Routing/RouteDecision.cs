using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Syncfusion.AI.Core
{
    /// <summary>
    /// The router's answer to a <see cref="RouteRequest"/>.
    /// </summary>
    /// <remarks>
    /// Dispose the decision when the call is finished or cancelled, so any reserved budget is
    /// released.
    /// </remarks>
    /// <param name="IsAllowed">
    /// <c>true</c> when a provider was chosen.
    /// </param>
    /// <param name="Failure">
    /// Why the request was refused, or <see cref="RouteFailureKind.None"/>.
    /// </param>
    /// <param name="Provider">
    /// The chosen provider, or <c>null</c> when refused.
    /// </param>
    /// <param name="FallbackHops">
    /// How many fallback providers were tried.
    /// </param>
    /// <param name="PolicyTier">
    /// The tier that was used.
    /// </param>
    /// <param name="IsLocalOnly">
    /// <c>true</c> when only local providers were allowed.
    /// </param>
    /// <param name="Reason">
    /// Short explanation of the decision.
    /// </param>
    /// <param name="ReservationId">
    /// Identifier of the budget reservation. Not serialized.
    /// </param>
    /// <seealso cref="IRouteEngine.Route"/>
    public sealed record RouteDecision(
        bool IsAllowed,
        RouteFailureKind Failure,
        RouteProvider? Provider,
        int FallbackHops,
        RoutePolicyTier PolicyTier,
        bool IsLocalOnly,
        string Reason,
        [property: JsonIgnore] string? ReservationId = null) : IDisposable
    {
        /// <summary>
        /// Gets or sets the action that releases the reservation when the decision is disposed.
        /// </summary>
        /// <seealso cref="RouteDecision"/>
        [JsonIgnore]
        public Action? ReleaseCallback { get; init; }

        /// <summary>
        /// Releases the reservation, if there is one.
        /// </summary>
        /// <seealso cref="RouteDecision"/>
        public void Dispose() => ReleaseCallback?.Invoke();
    }
}
