using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The answer of one deployment, returned to <see cref="RouteExecutor.ExecuteChatAsync"/>.
/// </summary>
/// <param name="Content">
/// The answer text.
/// </param>
/// <param name="FinishReason">
/// Why the model stopped, or <c>null</c>.
/// </param>
/// <param name="ShouldTripCircuitBreaker">
/// <c>true</c> if a failure should count against the circuit breaker.
/// </param>
/// <seealso cref="RouteExecutor"/>
public sealed record RouteChatResponse(string Content, string? FinishReason, bool ShouldTripCircuitBreaker);
