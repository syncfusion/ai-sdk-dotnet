
namespace Syncfusion.AI.Core;

/// <summary>
/// Builds the value of the span attribute <c>sf.ai.warning</c>: a sorted, comma-joined list without
/// duplicates.
/// </summary>
internal static class SpanWarnings
{
    internal static string Append(string? existing, string code)
    {
        var codes = new SortedSet<string>(StringComparer.Ordinal) { code };
        if (!string.IsNullOrEmpty(existing))
            foreach (var c in existing.Split(',', StringSplitOptions.RemoveEmptyEntries)) codes.Add(c);
        return string.Join(',', codes);
    }
}
