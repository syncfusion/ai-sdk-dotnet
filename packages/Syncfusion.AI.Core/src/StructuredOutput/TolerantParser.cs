using System.Text;
using System.Text.Json.Nodes;

namespace Syncfusion.AI.Core;

/// <summary>
/// Reads the JSON text received so far (structured-output-streaming design D1). The rules match the
/// reference parser in the contract.
/// </summary>
internal sealed class TolerantParser(string text)
{
    private sealed record Parsed(JsonNode? Value, bool Done);

    private int _i;
    private readonly List<string> _complete = [];

    internal static TolerantSnapshot? Read(string text)
    {
        var parser = new TolerantParser(text);
        var root = parser.ReadValue("");
        return root is null ? null : new TolerantSnapshot(root.Value, parser._complete);
    }

    private void SkipSpace()
    {
        while (_i < text.Length && char.IsWhiteSpace(text[_i])) _i++;
    }

    private static string Escape(string key) => key.Replace("~", "~0").Replace("/", "~1");

    private (string Text, bool Done) ReadString()
    {
        _i++;
        var output = new System.Text.StringBuilder();
        while (_i < text.Length)
        {
            var ch = text[_i];
            if (ch == '"')
            {
                _i++;
                return (output.ToString(), true);
            }
            if (ch != '\\')
            {
                output.Append(ch);
                _i++;
                continue;
            }
            if (_i + 1 >= text.Length) break;
            var next = text[_i + 1];
            if (next == 'u')
            {
                if (_i + 6 > text.Length) break;
                output.Append(int.TryParse(text.AsSpan(_i + 2, 4), System.Globalization.NumberStyles.HexNumber, null, out var code) ? (char)code : '\0');
                _i += 6;
            }
            else
            {
                output.Append(next switch { 'n' => '\n', 't' => '\t', 'r' => '\r', 'b' => '\b', 'f' => '\f', _ => next });
                _i += 2;
            }
        }
        _i = text.Length;
        return (output.ToString(), false);
    }

    private static bool IsTokenChar(char c) => c is '-' or '+' or '.' or 'e' or 'E' or (>= '0' and <= '9') or (>= 'a' and <= 'z');

    private Parsed? ReadValue(string path)
    {
        SkipSpace();
        if (_i >= text.Length) return null;
        var ch = text[_i];
        Parsed result;
        if (ch is '{' or '[')
        {
            var isObject = ch == '{';
            var members = new JsonObject();
            var items = new JsonArray();
            Parsed Open() => new(isObject ? members : items, false);
            _i++;
            for (; ; )
            {
                SkipSpace();
                if (_i >= text.Length) return Open();
                if (text[_i] == (isObject ? '}' : ']'))
                {
                    _i++;
                    break;
                }
                if (text[_i] == ',')
                {
                    _i++;
                    continue;
                }
                var key = items.Count.ToString(System.Globalization.CultureInfo.InvariantCulture);
                if (isObject)
                {
                    if (text[_i] != '"') return Open();
                    var name = ReadString();
                    if (!name.Done) return Open();
                    key = name.Text;
                    SkipSpace();
                    if (_i >= text.Length || text[_i] != ':') return Open();
                    _i++;
                }
                var child = ReadValue($"{path}/{Escape(key)}");
                if (child is null) return Open();
                if (isObject) members[key] = child.Value;
                else items.Add(child.Value);
                if (!child.Done) return Open();
            }
            result = new Parsed(isObject ? members : items, true);
        }
        else if (ch == '"')
        {
            var s = ReadString();
            result = new Parsed(JsonValue.Create(s.Text), s.Done);
        }
        else
        {
            var start = _i;
            while (_i < text.Length && IsTokenChar(text[_i])) _i++;
            if (_i >= text.Length) return null;
            result = new Parsed(JsonNode.Parse(text.AsSpan(start, _i - start).ToString()), true);
        }
        if (result.Done) _complete.Add(path);
        return result;
    }
}
