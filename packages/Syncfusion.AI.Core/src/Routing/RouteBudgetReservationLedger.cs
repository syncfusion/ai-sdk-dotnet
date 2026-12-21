using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// Holds and releases parts of tenant budgets, then adjusts them to the real use.
/// </summary>
/// <remarks>
/// Reserved amounts are added to the budget's used totals right away, so concurrent calls cannot
/// spend the same budget twice.
/// </remarks>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Core;
///
/// var ledger = new RouteBudgetReservationLedger();
/// ledger.RegisterBudget(new RouteTenantBudget("tenant-1", tokenLimit: 1000));
/// var key = "tenant-1"; // the tenant budget key is the tenant id
///
/// var reservation = ledger.TryReserve(key, estimatedTokens: 400, estimatedCostUsd: 0.01m);
/// Console.WriteLine(reservation is not null); // True
/// var reconciled = ledger.Reconcile(reservation!.Id, actualTokens: 350, actualCostUsd: 0.008m);
/// Console.WriteLine(reconciled); // True
///
/// var tooBig = ledger.TryReserve(key, estimatedTokens: 5000, estimatedCostUsd: 0.1m);
/// Console.WriteLine(tooBig is null); // True
/// </code>
/// </example>
/// <seealso cref="RouteTenantBudget"/>
/// <seealso cref="RouteBudgetReservation"/>
public sealed class RouteBudgetReservationLedger
{
    private readonly Dictionary<string, RouteTenantBudget> _budgets = new(StringComparer.Ordinal);
    private readonly Dictionary<string, RouteBudgetReservation> _activeReservations = new(StringComparer.Ordinal);
    private readonly object _gate = new();

    /// <summary>
    /// Adds a budget, or replaces the one with the same key.
    /// </summary>
    /// <param name="budget">
    /// The budget to register.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="budget"/> is <c>null</c>.
    /// </exception>
    /// <seealso cref="RouteBudgetReservationLedger"/>
    /// <seealso cref="RouteTenantBudget"/>
    public void RegisterBudget(RouteTenantBudget budget)
    {
        ArgumentNullException.ThrowIfNull(budget);
        lock (_gate)
        {
            var key = RouteInProcessEngine.BuildBudgetKey(budget.TenantId, budget.BillingPeriod, budget.UserId, budget.Day);
            _budgets[key] = budget;
        }
    }

    /// <summary>
    /// Gets a budget by key.
    /// </summary>
    /// <param name="budgetKey">
    /// The budget key: the tenant id, <c>period:tenant:period</c> or <c>user:tenant:user:day</c>.
    /// </param>
    /// <returns>
    /// The budget, or <c>null</c> if none is registered.
    /// </returns>
    /// <seealso cref="RouteBudgetReservationLedger"/>
    /// <seealso cref="RouteTenantBudget"/>
    public RouteTenantBudget? GetBudget(string budgetKey)
    {
        lock (_gate)
        {
            return _budgets.GetValueOrDefault(budgetKey);
        }
    }

    /// <summary>
    /// Holds part of a budget for a call.
    /// </summary>
    /// <param name="budgetKey">
    /// The budget to hold from.
    /// </param>
    /// <param name="estimatedTokens">
    /// Tokens to hold. Negative values count as 0.
    /// </param>
    /// <param name="estimatedCostUsd">
    /// Cost to hold, in US dollars. Negative values count as 0.
    /// </param>
    /// <param name="reservationId">
    /// An identifier to use, or <c>null</c> to generate one.
    /// </param>
    /// <returns>
    /// The reservation, or <c>null</c> if the budget is unknown or the hold would pass the token or
    /// cost limit.
    /// </returns>
    /// <seealso cref="RouteBudgetReservationLedger"/>
    /// <seealso cref="RouteBudgetReservation"/>
    public RouteBudgetReservation? TryReserve(
        string budgetKey,
        int estimatedTokens,
        decimal estimatedCostUsd,
        string? reservationId = null)
    {
        lock (_gate)
        {
            if (!_budgets.TryGetValue(budgetKey, out var budget))
                return null;

            var nextTokens = budget.TokensUsed + Math.Max(0, estimatedTokens);
            var nextCost = budget.CostUsedUsd + Math.Max(0m, estimatedCostUsd);
            if (nextTokens > budget.TokenLimit)
                return null;
            if (budget.CostLimitUsd is { } costLimit && nextCost > costLimit)
                return null;

            budget.TokensUsed = nextTokens;
            budget.CostUsedUsd = Math.Round(nextCost, 8);
            var res = new RouteBudgetReservation(
                reservationId ?? $"res-{Guid.NewGuid():N}",
                budgetKey,
                Math.Max(0, estimatedTokens),
                Math.Max(0m, estimatedCostUsd));
            _activeReservations[res.Id] = res;
            return res;
        }
    }

    /// <summary>
    /// Cancels a hold and gives the amount back to the budget.
    /// </summary>
    /// <param name="reservationId">
    /// The reservation.
    /// </param>
    /// <returns>
    /// <c>true</c> if a reservation was found.
    /// </returns>
    /// <seealso cref="RouteBudgetReservationLedger"/>
    public bool Release(string reservationId)
    {
        lock (_gate)
        {
            if (!_activeReservations.Remove(reservationId, out var res))
                return false;
            if (_budgets.TryGetValue(res.BudgetKey, out var budget))
            {
                budget.TokensUsed = Math.Max(0, budget.TokensUsed - res.ReservedTokens);
                budget.CostUsedUsd = Math.Max(0m, Math.Round(budget.CostUsedUsd - res.ReservedCostUsd, 8));
            }
            return true;
        }
    }

    /// <summary>
    /// Replaces a hold with the real use.
    /// </summary>
    /// <param name="reservationId">
    /// The reservation.
    /// </param>
    /// <param name="actualTokens">
    /// Tokens the call used.
    /// </param>
    /// <param name="actualCostUsd">
    /// Cost of the call, in US dollars.
    /// </param>
    /// <returns>
    /// <c>true</c> if a reservation was found.
    /// </returns>
    /// <seealso cref="RouteBudgetReservationLedger"/>
    public bool Reconcile(string reservationId, int actualTokens, decimal actualCostUsd)
    {
        lock (_gate)
        {
            if (!_activeReservations.Remove(reservationId, out var res))
                return false;
            if (_budgets.TryGetValue(res.BudgetKey, out var budget))
            {
                var tokenDelta = Math.Max(0, actualTokens) - res.ReservedTokens;
                var costDelta = Math.Max(0m, actualCostUsd) - res.ReservedCostUsd;
                budget.TokensUsed = Math.Max(0, budget.TokensUsed + tokenDelta);
                budget.CostUsedUsd = Math.Max(0m, Math.Round(budget.CostUsedUsd + costDelta, 8));
            }
            return true;
        }
    }
}
