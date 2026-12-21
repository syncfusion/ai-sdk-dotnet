using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Syncfusion.AI.Core
{
    /// <summary>
    /// The speed and quality level a request needs.
    /// </summary>
    /// <remarks>
    /// <c>Fast</c> favors low latency, <c>Balanced</c> is the default trade-off, and
    /// <c>Reasoning</c> favors answer quality.
    /// </remarks>
    /// <seealso cref="RouteProvider"/>
    public enum RoutePolicyTier
    {
        /// <summary>
        /// Favors low latency.
        /// </summary>
        /// <seealso cref="RoutePolicyTier"/>
        /// <seealso cref="RouteOptions"/>
        /// <seealso cref="RouteDecision"/>
        Fast,
        /// <summary>
        /// Balances speed and quality. This is the usual default.
        /// </summary>
        /// <seealso cref="RoutePolicyTier"/>
        /// <seealso cref="RouteOptions"/>
        /// <seealso cref="RouteDecision"/>
        Balanced,
        /// <summary>
        /// Favors answer quality over speed.
        /// </summary>
        /// <seealso cref="RoutePolicyTier"/>
        /// <seealso cref="RouteOptions"/>
        /// <seealso cref="RouteDecision"/>
        Reasoning,
    }
}
