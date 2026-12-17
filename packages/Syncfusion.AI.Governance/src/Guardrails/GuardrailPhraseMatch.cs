namespace Syncfusion.AI.Governance;

internal static class GuardrailPhraseMatch
{
    internal static bool ContainsAnyPhrase(string text, params string[] phrases)
    {
        for (var i = 0; i < phrases.Length; i++)
        {
            if (text.Contains(phrases[i], StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    // For caseless scripts (CJK, Arabic) Ordinal equals OrdinalIgnoreCase but stays on the
    // vectorized search path.
    internal static bool ContainsAnyCaselessPhrase(string text, params string[] phrases)
    {
        for (var i = 0; i < phrases.Length; i++)
        {
            if (text.Contains(phrases[i], StringComparison.Ordinal))
                return true;
        }
        return false;
    }
}
