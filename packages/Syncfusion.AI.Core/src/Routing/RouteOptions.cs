using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Syncfusion.AI.Core
{
    /// <summary>
    /// Per-run inputs for the context engine and router hooks.
    /// </summary>
    /// <param name="TaskKind">
    /// The kind of task, for the router, or <c>null</c>. Default: <c>null</c>.
    /// </param>
    /// <param name="PolicyTier">
    /// The policy tier, for the router, or <c>null</c>. Default: <c>null</c>.
    /// </param>
    /// <param name="PinnedItemIds">
    /// Context items to always include, or <c>null</c>. Default: <c>null</c>.
    /// </param>
    /// <param name="TokenBudget">
    /// The most tokens of context, or <c>null</c> for the engine's default. Default: <c>null</c>.
    /// </param>
    /// <param name="IsOffline">
    /// <c>true</c> to route only to local models. Default: <c>false</c>.
    /// </param>
    /// <seealso cref="RouteTaskKind"/>
    /// <seealso cref="RoutePolicyTier"/>
    /// <seealso cref="SfRunner"/>
    public sealed record RouteOptions(
        RouteTaskKind? TaskKind = null,
        RoutePolicyTier? PolicyTier = null,
        IReadOnlyList<string>? PinnedItemIds = null,
        int? TokenBudget = null,
        bool IsOffline = false)
    {
        /// <summary>
        /// The names of the providers to try, in order, when <c>SfRunner</c> is built from a
        /// provider list. The first is the primary and the
        /// rest are the fallbacks; a provider that is not listed is never called. <c>null</c> means
        /// no order. It is ignored without a provider list.
        /// </summary>
        /// <seealso cref="SfRunner"/>
        public IReadOnlyList<string>? Order { get; init; }
    }
}
