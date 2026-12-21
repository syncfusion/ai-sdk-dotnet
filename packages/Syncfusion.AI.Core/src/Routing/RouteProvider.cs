using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Syncfusion.AI.Core
{
    /// <summary>
    /// A model endpoint the router can choose.
    /// </summary>
    /// <param name="ProviderId">
    /// Provider identifier.
    /// </param>
    /// <param name="ModelId">
    /// Model identifier.
    /// </param>
    /// <param name="IsLocalOrOnPrem">
    /// <c>true</c> when the model runs on the device or on premises.
    /// </param>
    /// <param name="IsHealthy">
    /// <c>false</c> to take the provider out of rotation.
    /// </param>
    /// <param name="Tiers">
    /// Policy tiers the provider serves, or <c>null</c> for all.
    /// </param>
    /// <param name="TaskKinds">
    /// Task kinds the provider serves, or <c>null</c> for all.
    /// </param>
    /// <param name="SimulatedFailure">
    /// A simulated failure, used in tests.
    /// </param>
    /// <seealso cref="IRouteEngine"/>
    public sealed record RouteProvider(
        string ProviderId,
        string ModelId,
        bool IsLocalOrOnPrem = false,
[property: System.Text.Json.Serialization.JsonPropertyName("healthy")] bool IsHealthy = true,
        IReadOnlyList<RoutePolicyTier>? Tiers = null,
        IReadOnlyList<RouteTaskKind>? TaskKinds = null,
[property: System.Text.Json.Serialization.JsonPropertyName("fails")] RouteProviderFailureKind SimulatedFailure = RouteProviderFailureKind.None);
}
