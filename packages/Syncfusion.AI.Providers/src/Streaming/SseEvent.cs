namespace Syncfusion.AI.Providers;

/// <summary>
/// One server-sent event.
/// </summary>
internal readonly record struct SseEvent(string Event, string Data);
