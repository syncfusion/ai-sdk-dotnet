namespace Syncfusion.AI.Providers;

/// <summary>
/// One AWS event-stream frame: its string headers and its payload.
/// </summary>
internal sealed record EventStreamFrame(Dictionary<string, string> Headers, byte[] Payload);
