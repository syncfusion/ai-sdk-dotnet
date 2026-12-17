using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Syncfusion.AI.Core
{
    /// <summary>
    /// Why the router refused a request.
    /// </summary>
    /// <remarks>
    /// Values: <c>None</c>, <c>PolicyBlocked</c> (a policy forbids every provider) and
    /// <c>QuotaExceeded</c> (the tenant budget is used up).
    /// </remarks>
    /// <seealso cref="RouteDecision"/>
    public enum RouteFailureKind
    {
        /// <summary>
        /// The request was routed.
        /// </summary>
        /// <seealso cref="RouteFailureKind"/>
        /// <seealso cref="RouteDecision"/>
        None,
        /// <summary>
        /// A policy forbids every available provider.
        /// </summary>
        /// <seealso cref="RouteFailureKind"/>
        /// <seealso cref="RouteDecision"/>
        PolicyBlocked,
        /// <summary>
        /// The tenant budget is used up.
        /// </summary>
        /// <seealso cref="RouteFailureKind"/>
        /// <seealso cref="RouteDecision"/>
        QuotaExceeded,
    }
}
