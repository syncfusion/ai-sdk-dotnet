namespace Syncfusion.AI.Governance;

/// <summary>
/// Whether a SQL statement reads or changes data.
/// </summary>
internal enum SqlQueryAccessKind
{
    /// <summary>
    /// The statement only reads data.
    /// </summary>
    Read,
    /// <summary>
    /// The statement changes data or the structure of the database.
    /// </summary>
    Write,
}
