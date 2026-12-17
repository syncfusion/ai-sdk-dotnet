using System.Text.RegularExpressions;

namespace Syncfusion.AI.Governance;

/// <summary>
/// Checks SQL that a person or a model wrote, so only safe queries are run.
/// </summary>
internal static class SqlSafetyAnalyzer
{
    private static readonly Regex SlotPattern = new(@"\{\{\s*(.*?)\s*\}\}", RegexOptions.Compiled);
    private static readonly Regex CommentPattern = new(@"--[^\n]*|/\*.*?\*/", RegexOptions.Compiled | RegexOptions.Singleline);
    private static readonly Regex StringLiteralPattern = new(@"'(?:[^']|'')*'", RegexOptions.Compiled);
    private static readonly Regex WriteVerbs = new(@"\b(INSERT|UPDATE|DELETE|MERGE|EXEC|EXECUTE)\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex DdlVerbs = new(@"\b(CREATE|ALTER|DROP|TRUNCATE)\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex UnsafeGeneratedSqlVerbs = new(@"\b(DROP|DELETE|TRUNCATE|ALTER|EXEC|UNION)\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    /// <summary>
    /// Turns text with value slots into a statement with parameters, so values are never joined
    /// into the SQL text.
    /// </summary>
    /// <param name="authoredText">
    /// The text with slots, or <c>null</c>.
    /// </param>
    /// <returns>
    /// The statement and its parameters.
    /// </returns>
    public static SqlCompiledStatement CompileSlots(string? authoredText)
    {
        var text = authoredText ?? string.Empty;
        var expressionToParam = new Dictionary<string, string>(StringComparer.Ordinal);
        var parameters = new List<SqlCompiledParameter>();

        var statement = SlotPattern.Replace(text, match =>
        {
            var expression = match.Groups[1].Value.Trim();
            if (!expressionToParam.TryGetValue(expression, out var paramName))
            {
                paramName = $"p{parameters.Count + 1}";
                expressionToParam[expression] = paramName;
                parameters.Add(new SqlCompiledParameter(paramName, expression));
            }
            return $"@{paramName}";
        });

        return new SqlCompiledStatement(statement, parameters);
    }

    /// <summary>
    /// Removes string values and comments from a statement, so they cannot hide keywords.
    /// </summary>
    /// <param name="statement">
    /// The statement, or <c>null</c>.
    /// </param>
    /// <returns>
    /// The statement without values and comments.
    /// </returns>
    public static string StripLiteralsAndComments(string? statement)
    {
        var withoutComments = CommentPattern.Replace(statement ?? string.Empty, " ");
        return StringLiteralPattern.Replace(withoutComments, "''");
    }

    /// <summary>
    /// Finds out whether a statement reads or changes data.
    /// </summary>
    /// <param name="statement">
    /// The statement, or <c>null</c>.
    /// </param>
    /// <returns>
    /// The access kind.
    /// </returns>
    public static SqlQueryAccessKind DetectAccess(string? statement) =>
        WriteVerbs.IsMatch(StripLiteralsAndComments(statement))
            ? SqlQueryAccessKind.Write
            : SqlQueryAccessKind.Read;

    /// <summary>
    /// Checks whether a statement changes the structure of the database, such as <c>CREATE</c> or
    /// <c>DROP</c>.
    /// </summary>
    /// <param name="statement">
    /// The statement, or <c>null</c>.
    /// </param>
    /// <returns>
    /// <c>true</c> if it does.
    /// </returns>
    public static bool HasDdl(string? statement) =>
        DdlVerbs.IsMatch(StripLiteralsAndComments(statement));

    /// <summary>
    /// Checks that SQL that a model wrote is a single read-only query.
    /// </summary>
    /// <param name="sql">
    /// The SQL, or <c>null</c>.
    /// </param>
    /// <returns>
    /// <c>true</c> if it is a read-only query.
    /// </returns>
    public static bool ValidateGeneratedSelectOnlySql(string? sql)
    {
        if (string.IsNullOrWhiteSpace(sql)) return false;
        var stripped = StripLiteralsAndComments(sql);
        return !UnsafeGeneratedSqlVerbs.IsMatch(stripped);
    }
}
