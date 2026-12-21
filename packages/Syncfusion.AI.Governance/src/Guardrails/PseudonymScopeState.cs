namespace Syncfusion.AI.Governance;

internal sealed class PseudonymScopeState
{
    public Dictionary<string, string> PseudonymToRaw { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, string> RawToPseudonym { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, int> Counters { get; } = new(StringComparer.Ordinal);
}
