using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// A hold on part of a budget for a call that is in progress.
/// </summary>
/// <param name="Id">
/// Reservation identifier.
/// </param>
/// <param name="BudgetKey">
/// The budget the hold is on.
/// </param>
/// <param name="ReservedTokens">
/// Tokens held.
/// </param>
/// <param name="ReservedCostUsd">
/// Cost held, in US dollars.
/// </param>
/// <seealso cref="RouteBudgetReservationLedger"/>
public sealed record RouteBudgetReservation(
    string Id,
    string BudgetKey,
    int ReservedTokens,
    decimal ReservedCostUsd);
