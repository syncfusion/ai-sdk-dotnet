namespace Syncfusion.AI.Providers;

/// <summary>
/// Reads server-sent events from text pieces. A piece may end anywhere, including inside a line or
/// between CR and LF.
/// </summary>
internal sealed class SseParser
{
    private string _buffer = "";
    private string _event = "";
    private readonly List<string> _data = [];

    public List<SseEvent> Push(string chunk)
    {
        _buffer += chunk;
        var events = new List<SseEvent>();
        var start = 0;
        var i = 0;
        while (i < _buffer.Length)
        {
            var c = _buffer[i];
            if (c != '\r' && c != '\n')
            {
                i++;
                continue;
            }
            // A CR at the very end may be the first half of CRLF: wait for the next piece.
            if (c == '\r' && i + 1 == _buffer.Length) break;
            Line(_buffer[start..i], events);
            i += c == '\r' && _buffer[i + 1] == '\n' ? 2 : 1;
            start = i;
        }
        _buffer = _buffer[start..];
        return events;
    }

    /// <summary>
    /// Ends the stream. A last line without a newline, and an event without its blank line, still
    /// count.
    /// </summary>
    public List<SseEvent> End()
    {
        var events = new List<SseEvent>();
        if (_buffer.Length > 0) Line(_buffer, events);
        _buffer = "";
        Line("", events);
        return events;
    }

    private void Line(string line, List<SseEvent> events)
    {
        if (line.Length == 0)
        {
            if (_data.Count > 0 || _event.Length > 0) events.Add(new SseEvent(_event, string.Join("\n", _data)));
            _event = "";
            _data.Clear();
            return;
        }
        if (line[0] == ':') return;
        var colon = line.IndexOf(':');
        var field = colon == -1 ? line : line[..colon];
        var value = colon == -1 ? "" : line[(colon + 1)..];
        if (value.StartsWith(' ')) value = value[1..];
        if (field == "data") _data.Add(value);
        else if (field == "event") _event = value;
    }
}
