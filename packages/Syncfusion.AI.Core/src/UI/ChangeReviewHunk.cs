using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;


namespace Syncfusion.AI.Core;

/// <summary>
/// One part of a proposed change, which the reviewer accepts or rejects on its own.
/// </summary>
/// <param name="Id">
/// The part identifier.
/// </param>
/// <param name="Summary">
/// A short description.
/// </param>
/// <param name="IsAccepted">
/// <c>true</c> if the reviewer accepted it.
/// </param>
/// <param name="OldText">
/// The current text, or <c>null</c>.
/// </param>
/// <param name="NewText">
/// The proposed text, or <c>null</c>.
/// </param>
/// <param name="TabularChange">
/// The change, for a table cell, or <c>null</c>.
/// </param>
/// <seealso cref="ChangeReviewCellChange"/>
/// <seealso cref="ChangeReviewViewModel"/>
public sealed record ChangeReviewHunk(
    string Id,
    string Summary,
    bool IsAccepted = true,
    string? OldText = null,
    string? NewText = null,
    ChangeReviewCellChange? TabularChange = null);
