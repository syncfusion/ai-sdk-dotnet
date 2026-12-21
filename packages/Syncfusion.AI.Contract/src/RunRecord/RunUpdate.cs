using System.Text.Json;

namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// One streamed event from a run.
    /// </summary>
    /// <param name="RunId">
    /// The run that emitted the event.
    /// </param>
    /// <param name="SequenceNumber">
    /// Position of the event in the run's stream, starting at the first event.
    /// </param>
    /// <param name="EventKind">
    /// The event name. See <see cref="RunUpdateEventKinds"/>.
    /// </param>
    /// <param name="Payload">
    /// Event data as JSON.
    /// </param>
    /// <param name="EmittedAtUtc">
    /// Time the event was emitted, as an RFC 3339 UTC timestamp.
    /// </param>
    /// <seealso cref="RunRecord"/>
    public sealed record RunUpdate(
        string RunId,
        int SequenceNumber,
        string EventKind,
        JsonElement Payload,
        string EmittedAtUtc);
}
