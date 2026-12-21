using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Syncfusion.AI.Core
{
    /// <summary>
    /// Chooses which model provider handles a request, with limits and fallback.
    /// </summary>
    /// <seealso cref="RouteRequest"/>
    /// <seealso cref="RouteDecision"/>
    public interface IRouteEngine
    {
        /// <summary>
        /// Chooses a provider for a request.
        /// </summary>
        /// <param name="request">
        /// The request to route.
        /// </param>
        /// <returns>
        /// The decision. Check <see cref="RouteDecision.IsAllowed"/>.
        /// </returns>
        /// <seealso cref="IRouteEngine"/>
        /// <seealso cref="RouteDecision"/>
        /// <seealso cref="RouteRequest"/>
        RouteDecision Route(RouteRequest request);
        /// <summary>
        /// Settles a budget reservation with the real usage.
        /// </summary>
        /// <param name="reservationId">
        /// The reservation to settle, or <c>null</c>.
        /// </param>
        /// <param name="actualTokens">
        /// Tokens used, or <c>null</c> to use the reserved amount.
        /// </param>
        /// <param name="actualCostUsd">
        /// Cost in US dollars, or <c>null</c> to use the reserved amount.
        /// </param>
        /// <remarks>
        /// The default implementation does nothing.
        /// </remarks>
        /// <seealso cref="IRouteEngine"/>
        void SettleReservation(string? reservationId, int? actualTokens = null, decimal? actualCostUsd = null) { }
        /// <summary>
        /// Releases a budget reservation without using it.
        /// </summary>
        /// <param name="reservationId">
        /// The reservation to release, or <c>null</c>.
        /// </param>
        /// <remarks>
        /// The default implementation does nothing.
        /// </remarks>
        /// <seealso cref="IRouteEngine"/>
        void ReleaseReservation(string? reservationId) { }
        /// <summary>
        /// Clears the recorded fallback events.
        /// </summary>
        /// <remarks>
        /// The default implementation does nothing.
        /// </remarks>
        /// <seealso cref="IRouteEngine"/>
        void ResetHopEvents() { }
        /// <summary>
        /// Records whether a provider call succeeded, to track provider health.
        /// </summary>
        /// <param name="providerId">
        /// The provider that was called.
        /// </param>
        /// <param name="outcome">
        /// How the call ended. <see cref="RouteOutcome.Failed"/> counts towards taking the provider
        /// out of rotation.
        /// </param>
        /// <param name="failure">
        /// What is known about the failure, or <c>null</c>.
        /// </param>
        /// <param name="tenantId">
        /// Tenant that made the call, or <c>null</c>.
        /// </param>
        /// <param name="nowMs">
        /// Current time in Unix milliseconds, or <c>null</c> to use the system clock.
        /// </param>
        /// <remarks>
        /// The default implementation does nothing.
        /// </remarks>
        /// <seealso cref="IRouteEngine"/>
        /// <seealso cref="RouteOutcome"/>
        /// <seealso cref="RouteFailure"/>
        void RecordProviderOutcome(
            string providerId,
            RouteOutcome outcome,
            RouteFailure? failure = null,
            string? tenantId = null,
            long? nowMs = null)
        { }
    }
}
