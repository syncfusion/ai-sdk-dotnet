using System.Text.Json;
using System.Text.Json.Nodes;

namespace Syncfusion.AI.Core;

/// <summary>
/// Remembers the most recent partial values so a tool action fed with one is refused. Best effort:
/// it recognises the same
/// <see cref="JsonElement"/>, not a copy, and forgets old values, so the rule in the docs still
/// applies.
/// </summary>
internal static class PartialRegistry
{
    private const int Remembered = 256;
    private static readonly object Gate = new();
    private static readonly Queue<List<JsonElement>> Order = new();
    private static readonly HashSet<JsonElement> Known = [];

    internal static StructuredPartialJson Track(JsonNode? node, bool isComplete, IReadOnlyList<string> completePaths)
    {
        var element = JsonSerializer.SerializeToElement(node);
        var all = new List<JsonElement>();
        Collect(element, all);
        lock (Gate)
        {
            foreach (var item in all) Known.Add(item);
            Order.Enqueue(all);
            while (Order.Count > Remembered)
                foreach (var old in Order.Dequeue()) Known.Remove(old);
        }
        return new StructuredPartialJson(node, element, isComplete, completePaths);
    }

    internal static bool IsPartial(JsonElement? value)
    {
        if (value is not { } element) return false;
        lock (Gate) return Known.Contains(element);
    }

    private static void Collect(JsonElement element, List<JsonElement> into)
    {
        if (element.ValueKind is not (JsonValueKind.Object or JsonValueKind.Array)) return;
        into.Add(element);
        if (element.ValueKind == JsonValueKind.Object)
            foreach (var property in element.EnumerateObject()) Collect(property.Value, into);
        else
            foreach (var item in element.EnumerateArray()) Collect(item, into);
    }
}
