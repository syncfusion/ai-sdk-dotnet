using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// A moving average of latency that weights recent calls more than older ones.
/// </summary>
/// <remarks>
/// EWMA means exponentially weighted moving average. Each new value counts <c>alpha</c> and the old
/// average counts <c>1 - alpha</c>.
/// </remarks>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Core;
///
/// var latency = new RouteLatencyRecord(alpha: 0.5);
/// latency.Observe(100);
/// latency.Observe(200);
/// Console.WriteLine(latency.Value); // 150
/// Console.WriteLine(latency.IsKnown(minSamples: 2)); // True
/// </code>
/// </example>
/// <seealso cref="RouteExecutor"/>
public sealed class RouteLatencyRecord
{
    private readonly double _alpha;

    /// <summary>
    /// Creates an average.
    /// </summary>
    /// <param name="alpha">
    /// Weight of a new value, greater than 0 and at most 1. Defaults to 0.3.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="alpha"/> is outside the range.
    /// </exception>
    /// <seealso cref="RouteCircuitState"/>
    public RouteLatencyRecord(double alpha = 0.3)
    {
        if (alpha is <= 0.0 or > 1.0)
            throw new ArgumentOutOfRangeException(nameof(alpha), "the EWMA smoothing factor must be in (0,1]");
        _alpha = alpha;
    }

    /// <summary>
    /// Gets the current average in milliseconds, or <c>null</c> before the first value.
    /// </summary>
    /// <seealso cref="RouteLatencyRecord"/>
    public double? Value { get; private set; }
    /// <summary>
    /// Gets the number of values recorded.
    /// </summary>
    /// <seealso cref="RouteLatencyRecord"/>
    public int SampleCount { get; private set; }

    /// <summary>
    /// Adds a measurement.
    /// </summary>
    /// <param name="elapsedMs">
    /// The call duration in milliseconds.
    /// </param>
    /// <seealso cref="RouteLatencyRecord"/>
    public void Observe(double elapsedMs)
    {
        Value = Value is null ? elapsedMs : (Value.Value * (1.0 - _alpha)) + (elapsedMs * _alpha);
        SampleCount++;
    }

    /// <summary>
    /// Checks whether the average is based on enough values.
    /// </summary>
    /// <param name="minSamples">
    /// The number of values required.
    /// </param>
    /// <returns>
    /// <c>true</c> if at least that many values were recorded.
    /// </returns>
    /// <seealso cref="RouteLatencyRecord"/>
    public bool IsKnown(int minSamples) => Value is not null && SampleCount >= minSamples;
}
