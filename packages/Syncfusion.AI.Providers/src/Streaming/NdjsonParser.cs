namespace Syncfusion.AI.Providers;

/// <summary>
/// Reads newline-delimited JSON from text pieces. Blank lines are skipped.
/// </summary>
internal sealed class NdjsonParser
{
    private string _buffer = "";

    public List<string> Push(string chunk)
    {
        _buffer += chunk;
        var parts = _buffer.Split('\n');
        _buffer = parts[^1];
        return parts.Take(parts.Length - 1).Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
    }

    public List<string> End()
    {
        var last = _buffer.Trim();
        _buffer = "";
        return last.Length > 0 ? [last] : [];
    }
}
