using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Syncfusion.AI.Core
{
    /// <summary>
    /// A failure a provider reported, used in tests and health tracking.
    /// </summary>
    /// <remarks>
    /// Values: <c>None</c>, <c>Http429</c> (rate limited), <c>Http5xx</c> (server error) and
    /// <c>Timeout</c>.
    /// </remarks>
    /// <seealso cref="RouteProvider"/>
    public enum RouteProviderFailureKind
    {
        /// <summary>
        /// No failure.
        /// </summary>
        /// <seealso cref="RouteProviderFailureKind"/>
        /// <seealso cref="RouteProvider"/>
        None,
        /// <summary>
        /// The provider is rate limiting requests.
        /// </summary>
        /// <seealso cref="RouteProviderFailureKind"/>
        /// <seealso cref="RouteProvider"/>
        Http429,
        /// <summary>
        /// The provider returned a server error.
        /// </summary>
        /// <seealso cref="RouteProviderFailureKind"/>
        /// <seealso cref="RouteProvider"/>
        Http5xx,
        /// <summary>
        /// The provider did not answer in time.
        /// </summary>
        /// <seealso cref="RouteProviderFailureKind"/>
        /// <seealso cref="RouteProvider"/>
        Timeout,
    }
}
