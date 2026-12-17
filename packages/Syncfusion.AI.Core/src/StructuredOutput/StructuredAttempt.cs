using System.Text;
using System.Text.Json.Nodes;

namespace Syncfusion.AI.Core;

/// <summary>
/// Turns the text pieces of one answer attempt into partial and element updates.
/// </summary>
internal sealed class StructuredAttempt(int attempt, IReadOnlyList<string> arrays)
{
    private readonly StringBuilder _text = new();
    private int _chunks;
    private string _previous = "";
    private readonly HashSet<string> _seen = new(StringComparer.Ordinal);

    public int Attempt { get; } = attempt;

    public string Text => _text.ToString();

    public bool HasText => _chunks > 0;

    public List<StructuredUpdate> Push(string piece)
    {
        _text.Append(piece);
        _chunks++;
        var updates = new List<StructuredUpdate>();
        var snapshot = TolerantParser.Read(_text.ToString());
        if (snapshot is null) return updates;
        var root = snapshot.Value as JsonObject;
        foreach (var path in snapshot.CompletePaths.Where(p => !_seen.Contains(p)))
        {
            var parts = path.Split('/');
            if (parts.Length != 3 || !int.TryParse(parts[2], out var index)) continue;
            var name = parts[1].Replace("~1", "/").Replace("~0", "~");
            if (!arrays.Contains(name) || root?[name] is not JsonArray items) continue;
            updates.Add(new StructuredElementUpdate(Attempt, _chunks, $"/{parts[1]}", index, PartialRegistry.Track(items[index], true, [])));
        }
        foreach (var path in snapshot.CompletePaths) _seen.Add(path);
        var key = (snapshot.Value?.ToJsonString() ?? "null") + "\n" + string.Join("\n", snapshot.CompletePaths);
        if (key == _previous) return updates;
        _previous = key;
        updates.Add(new StructuredPartialUpdate(Attempt, _chunks, PartialRegistry.Track(snapshot.Value, snapshot.CompletePaths.Contains(""), snapshot.CompletePaths)));
        return updates;
    }
}
