namespace Syncfusion.AI.Governance;

/// <summary>
/// A SQL statement with its parameters.
/// </summary>
/// <param name="Text">
/// The statement, with parameter names in place of values.
/// </param>
/// <param name="Parameters">
/// The parameters.
/// </param>
internal sealed record SqlCompiledStatement(string Text, IReadOnlyList<SqlCompiledParameter> Parameters);
