using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// A trace span as it was sent to OpenTelemetry.
/// </summary>
/// <param name="Name">The span name.</param>
/// <param name="Kind">The kind of step.</param>
/// <param name="State">The outcome.</param>
/// <param name="Attributes">The attributes. Counts and costs are numbers, not text.</param>
/// <param name="StartTime">When the span started.</param>
/// <param name="EndTime">When the span ended.</param>
/// <seealso cref="SfOtelExporter"/>
public sealed record OtelExportedSpan(
    string Name,
    RunSpanKind Kind,
    RunSpanState State,
    IReadOnlyDictionary<string, object> Attributes,
    DateTimeOffset StartTime = default,
    DateTimeOffset EndTime = default);
