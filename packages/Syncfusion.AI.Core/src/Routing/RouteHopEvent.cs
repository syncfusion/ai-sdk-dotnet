using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// A provider failure that the router recorded.
/// </summary>
/// <param name="ProviderId">
/// The provider.
/// </param>
/// <param name="ErrorClass">
/// The error class. The default when none was given is <c>ModelError</c>.
/// </param>
/// <param name="RetryAfterSeconds">
/// How long the provider asked to wait, in seconds, or <c>null</c>.
/// </param>
/// <param name="StatusCode">
/// The HTTP status, or <c>null</c>.
/// </param>
/// <seealso cref="RouteInProcessEngine"/>
public sealed record RouteHopEvent(string ProviderId, string ErrorClass, int? RetryAfterSeconds, int? StatusCode);
