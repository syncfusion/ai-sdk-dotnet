using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// Guesses a request's task type from keywords, without calling a model.
/// </summary>
/// <example>
/// <code>
/// var result = RouteKeywordTaskHeuristic.ClassifyText("Please summarize this report");
/// // result.TaskType == RouteTaskClassificationKind.Summarisation
/// </code>
/// </example>
/// <seealso cref="RouteTaskClassificationKind"/>
public static class RouteKeywordTaskHeuristic
{
    /// <summary>
    /// The confidence of a keyword match: 0.55.
    /// </summary>
    /// <seealso cref="RouteKeywordTaskHeuristic"/>
    public const double MatchConfidence = 0.55;
    /// <summary>
    /// The confidence when no keyword matched: 0.30.
    /// </summary>
    /// <seealso cref="RouteKeywordTaskHeuristic"/>
    public const double GeneralConfidence = 0.30;

    private static readonly (RouteTaskClassificationKind Type, string[] Signals)[] Rules =
    [
        (RouteTaskClassificationKind.Coding, ["```", "def ", "func ", "class ", "import ", "npm ", "git ", "stack trace",
            "compile", "compiler", "exception", "traceback", "fix this bug", "refactor", "unit test",
            "null pointer", "segfault", ".py", ".cs", ".js", ".ts", ".java", "()", "{}", "=>"]),
        (RouteTaskClassificationKind.Extraction, ["extract", "parse", "pull out", "list all", "find all", "return json",
            "as json", "structured", "fields", "key-value", "table of"]),
        (RouteTaskClassificationKind.Summarisation, ["summarise", "summarize", "summary", "tl;dr", "tldr", "condense",
            "shorten", "key points", "in a sentence", "abstract of"]),
        (RouteTaskClassificationKind.Support, ["how do i", "how to", "reset my", "cannot log in", "can't log in",
            "not working", "error message", "help me", "troubleshoot", "billing", "refund",
            "cancel my", "account", "password"]),
    ];

    /// <summary>
    /// Classifies the task from the user's messages.
    /// </summary>
    /// <param name="messages">
    /// The conversation messages. Only user messages are used.
    /// </param>
    /// <returns>
    /// The task type and confidence.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="messages"/> is <c>null</c>.
    /// </exception>
    /// <seealso cref="RouteKeywordTaskHeuristic"/>
    /// <seealso cref="RouteTaskClassificationResult"/>
    public static RouteTaskClassificationResult Classify(IEnumerable<RunMessage> messages)
    {
        ArgumentNullException.ThrowIfNull(messages);
        var text = string.Join(
            "\n",
            messages
                .Where(m => m.Role == RunMessageKind.User)
                .Select(m => m.Text ?? "")
                .Where(t => t.Length > 0));

        return ClassifyText(text);
    }

    /// <summary>
    /// Classifies the task from text.
    /// </summary>
    /// <param name="userAndSystemText">
    /// The text to check, or <c>null</c>.
    /// </param>
    /// <returns>
    /// The first matching type in the order coding, extraction, summarization, support. Otherwise
    /// <see cref="RouteTaskClassificationKind.General"/>.
    /// </returns>
    /// <seealso cref="RouteKeywordTaskHeuristic"/>
    /// <seealso cref="RouteTaskClassificationResult"/>
    public static RouteTaskClassificationResult ClassifyText(string? userAndSystemText)
    {
        var text = userAndSystemText ?? "";
        if (text.Length == 0)
            return new RouteTaskClassificationResult(RouteTaskClassificationKind.General, GeneralConfidence, "keywords");

        foreach (var (type, signals) in Rules)
        {
            if (Array.Exists(signals, s => text.Contains(s, StringComparison.OrdinalIgnoreCase)))
                return new RouteTaskClassificationResult(type, MatchConfidence, "keywords");
        }

        return new RouteTaskClassificationResult(RouteTaskClassificationKind.General, GeneralConfidence, "keywords");
    }

    /// <summary>
    /// Shortens a user message and adds hints, to build a prompt for a classifier model.
    /// </summary>
    /// <param name="lastUserMessage">
    /// The latest user message, or <c>null</c>.
    /// </param>
    /// <param name="hasTools">
    /// <c>true</c> if the request includes tools.
    /// </param>
    /// <param name="wantsJson">
    /// <c>true</c> if the request asks for JSON.
    /// </param>
    /// <param name="maxChars">
    /// Maximum characters to keep. Defaults to 2000.
    /// </param>
    /// <returns>
    /// The shortened message followed by a line with the <c>has_tools</c> and <c>wants_json</c>
    /// flags.
    /// </returns>
    /// <seealso cref="RouteKeywordTaskHeuristic"/>
    internal static string TruncateClassifierPrompt(string? lastUserMessage, bool hasTools, bool wantsJson, int maxChars = 2000)
    {
        var raw = lastUserMessage ?? "";
        var truncated = raw.Length > maxChars ? raw[..maxChars] : raw;
        return $"{truncated}\n[has_tools={(hasTools ? "true" : "false")}; wants_json={(wantsJson ? "true" : "false")}]";
    }

    /// <summary>
    /// Checks that a model's suggested alias is allowed, and picks a safe one if it is not.
    /// </summary>
    /// <param name="proposedAlias">
    /// The alias the model suggested, or <c>null</c>.
    /// </param>
    /// <param name="allowedAliases">
    /// The allowed aliases, or <c>null</c> for <c>cheap</c>, <c>fast</c> and <c>best</c>.
    /// </param>
    /// <returns>
    /// The suggestion in lowercase if allowed. Otherwise <c>cheap</c> (or the first allowed alias)
    /// with the reason <c>out_of_set</c>.
    /// </returns>
    /// <seealso cref="RouteKeywordTaskHeuristic"/>
    /// <seealso cref="RouteAliasContainmentDecision"/>
    public static RouteAliasContainmentDecision ResolveAliasWithContainment(
        string? proposedAlias,
        IReadOnlyCollection<string>? allowedAliases)
    {
        var allowed = (allowedAliases is { Count: > 0 } ? allowedAliases : ["cheap", "fast", "best"])
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (!string.IsNullOrWhiteSpace(proposedAlias) && allowed.Contains(proposedAlias))
            return new RouteAliasContainmentDecision(proposedAlias.ToLowerInvariant(), null);

        var fallback = allowed.Contains("cheap") ? "cheap" : allowed.First().ToLowerInvariant();
        return new RouteAliasContainmentDecision(fallback, "out_of_set");
    }
}
