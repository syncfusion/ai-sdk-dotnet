using System.Text;

namespace Syncfusion.AI.Governance;

/// <summary>
/// Scans text that arrives in chunks, and finds personal data even when it is split between two
/// chunks.
/// </summary>
/// <seealso cref="SsrfValidationResult"/>
public sealed class GuardrailStreamScanner
{
    private readonly int _windowSize;
    private readonly StringBuilder _buffer = new();
    private readonly HashSet<string> _emittedMatches = new(StringComparer.Ordinal);

    /// <summary>
    /// Creates the scanner.
    /// </summary>
    /// <param name="windowSize">
    /// How many characters of earlier text are kept to find data that spans chunks. The default is
    /// 64.
    /// </param>
    /// <seealso cref="SsrfValidationResult"/>
    public GuardrailStreamScanner(int windowSize = 64)
    {
        _windowSize = Math.Max(32, windowSize);
    }

    /// <summary>
    /// Gets how many characters of earlier text are kept.
    /// </summary>
    /// <seealso cref="GuardrailStreamScanner"/>
    public int WindowSize => _windowSize;

    /// <summary>
    /// Adds a chunk of text and looks for personal data.
    /// </summary>
    /// <param name="chunk">
    /// The chunk, or <c>null</c>.
    /// </param>
    /// <returns>
    /// The matches that were found.
    /// </returns>
    /// <seealso cref="GuardrailStreamScanner"/>
    /// <seealso cref="PresidioEntitySpan"/>
    public IReadOnlyList<PresidioEntitySpan> Feed(string? chunk)
    {
        if (string.IsNullOrEmpty(chunk)) return [];
        _buffer.Append(chunk);
        var current = _buffer.ToString();
        var detected = PresidioAnonymizer.DetectEntities(current);
        var newlyFound = new List<PresidioEntitySpan>();
        foreach (var span in detected)
        {
            var key = $"{span.EntityType}:{span.RawValue}";
            if (_emittedMatches.Add(key))
                newlyFound.Add(span);
        }

        if (_buffer.Length > _windowSize * 2)
        {
            var removeCount = _buffer.Length - _windowSize;
            _buffer.Remove(0, removeCount);
        }
        return newlyFound;
    }

    /// <summary>
    /// Clears the kept text.
    /// </summary>
    /// <seealso cref="GuardrailStreamScanner"/>
    public void Reset()
    {
        _buffer.Clear();
        _emittedMatches.Clear();
    }
}
