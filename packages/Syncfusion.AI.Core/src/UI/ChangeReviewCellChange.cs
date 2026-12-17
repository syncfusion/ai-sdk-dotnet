using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;


namespace Syncfusion.AI.Core;

/// <summary>
/// A proposed change to one table cell.
/// </summary>
/// <param name="RowKey">
/// The row the cell is in.
/// </param>
/// <param name="ColumnName">
/// The column the cell is in.
/// </param>
/// <param name="OldValue">
/// The current value, or <c>null</c>.
/// </param>
/// <param name="NewValue">
/// The proposed value, or <c>null</c>.
/// </param>
/// <param name="OldFormula">
/// The current formula, or <c>null</c>.
/// </param>
/// <param name="NewFormula">
/// The proposed formula, or <c>null</c>.
/// </param>
/// <seealso cref="ChangeReviewHunk"/>
/// <seealso cref="ChangeReviewViewModel"/>
public sealed record ChangeReviewCellChange(
    string RowKey,
    string ColumnName,
    object? OldValue,
    object? NewValue,
    string? OldFormula = null,
    string? NewFormula = null);
