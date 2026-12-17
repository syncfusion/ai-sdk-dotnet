namespace Syncfusion.AI.Governance;

/// <summary>
/// A named value in a compiled SQL statement.
/// </summary>
/// <param name="Name">
/// The parameter name.
/// </param>
/// <param name="Expression">
/// The expression that gives its value.
/// </param>
internal sealed record SqlCompiledParameter(string Name, string Expression);
