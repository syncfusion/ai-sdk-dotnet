using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The state of a <see cref="RouteMemoryCircuitBreaker"/>.
/// </summary>
/// <seealso cref="RouteMemoryCircuitBreaker"/>
public enum RouteCircuitState
{
    /// <summary>
    /// Calls are allowed.
    /// </summary>
    /// <seealso cref="RouteCircuitState"/>
    /// <seealso cref="RouteMemoryCircuitBreaker"/>
    Closed,
    /// <summary>
    /// Calls are blocked because of repeated failures.
    /// </summary>
    /// <seealso cref="RouteCircuitState"/>
    /// <seealso cref="RouteMemoryCircuitBreaker"/>
    Open,
    /// <summary>
    /// The blocking period ended. One test call is allowed.
    /// </summary>
    /// <seealso cref="RouteCircuitState"/>
    /// <seealso cref="RouteMemoryCircuitBreaker"/>
    HalfOpen,
}
