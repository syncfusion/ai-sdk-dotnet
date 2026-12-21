namespace Syncfusion.AI.Contract;

/// <summary>
/// The payload of <c>span.recorded</c>.
/// </summary>
/// <param name="Span">
/// The span.
/// </param>
/// <seealso cref="RunSpan"/>
/// <seealso cref="RunUpdatePayload"/>
public sealed record SpanRecordedPayload(RunSpan Span) : RunUpdatePayload;
