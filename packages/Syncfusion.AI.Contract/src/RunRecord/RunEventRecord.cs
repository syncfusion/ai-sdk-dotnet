namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// A run event with its position in the run's event stream, as stored.
    /// </summary>
    /// <param name="RunId">
    /// The run the event belongs to.
    /// </param>
    /// <param name="SequenceNumber">
    /// Position in the stream. Used to resume after a gap.
    /// </param>
    /// <param name="EventKind">
    /// The event name. See <see cref="RunUpdateEventKinds"/>.
    /// </param>
    /// <param name="PayloadJson">
    /// Event data as a JSON string.
    /// </param>
    /// <param name="EmittedAtUtc">
    /// When the event was emitted, in UTC.
    /// </param>
    /// <seealso cref="RunUpdate"/>
    public sealed record RunEventRecord(
        string RunId,
        long SequenceNumber,
        string EventKind,
        string PayloadJson,
        DateTimeOffset EmittedAtUtc);
}
