using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Syncfusion.AI.Core
{
    /// <summary>
    /// Tracks a tenant's token and cost use and lets a caller reserve budget before a model call.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Call <see cref="TryReserve"/> before a model call and <c>Settle</c> after it with the
    /// real usage.
    /// Call <see cref="Release"/> if the call is cancelled. Reservations expire after
    /// <see cref="ReservationTtl"/>
    /// so a crashed caller cannot hold budget forever.
    /// </para>
    /// <para>
    /// Members are thread-safe.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// var budget = new RouteTenantBudget("acme", tokenLimit: 100_000) { CostLimitUsd = 5m };
    /// if (budget.TryReserve(2_000, 0.01m, out var id))
    /// {
    ///     // call the model, then record what it really used
    ///     budget.Settle(id, actualTokens: 1_850);
    /// }
    /// </code>
    /// </example>
    /// <param name="tenantId">
    /// Tenant identifier.
    /// </param>
    /// <param name="tokenLimit">
    /// Maximum tokens for the period.
    /// </param>
    /// <param name="tokensUsed">
    /// Tokens already used.
    /// </param>
    /// <seealso cref="IRouteEngine"/>
    public sealed class RouteTenantBudget(string tenantId, int tokenLimit, int tokensUsed = 0)
    {
        /// <summary>
        /// The default reservation lifetime: 300,000 ms (5 minutes).
        /// </summary>
        /// <seealso cref="RouteTenantBudget"/>
        public const long DefaultReservationTtl = 300_000L;

        private readonly object _syncRoot = new();
        private readonly Dictionary<string, (int Tokens, decimal CostUsd, long ExpiresAtMs)> _reservations = new(StringComparer.Ordinal);
        private int _committedTokensUsed = tokensUsed;
        private int _reservedTokens;
        private decimal _committedCostUsedUsd;
        private long _reservationTtl = DefaultReservationTtl;
        private decimal _reservedCostUsd;

        internal object SyncRoot => _syncRoot;

        /// <summary>
        /// Gets the tenant identifier.
        /// </summary>
        /// <seealso cref="RouteTenantBudget"/>
        public string TenantId { get; } = tenantId;
        /// <summary>
        /// Gets the maximum tokens for the period.
        /// </summary>
        /// <seealso cref="RouteTenantBudget"/>
        public int TokenLimit { get; } = tokenLimit;
        /// <summary>
        /// Gets the maximum cost in US dollars, or <c>null</c> when there is no cost limit.
        /// </summary>
        /// <seealso cref="RouteTenantBudget"/>
        public decimal? CostLimitUsd { get; init; }
        /// <summary>
        /// Gets the cost already used in US dollars when the budget is created. Defaults to 0.
        /// </summary>
        /// <seealso cref="RouteTenantBudget"/>
        public decimal InitialCostUsedUsd { get => _committedCostUsedUsd; init => _committedCostUsedUsd = value; }
        /// <summary>
        /// Gets the billing period label, or <c>null</c>.
        /// </summary>
        /// <seealso cref="RouteTenantBudget"/>
        public string? BillingPeriod { get; init; }
        /// <summary>
        /// Gets the user the budget applies to, or <c>null</c> for the whole tenant.
        /// </summary>
        /// <seealso cref="RouteTenantBudget"/>
        public string? UserId { get; init; }
        /// <summary>
        /// Gets the day the budget applies to, or <c>null</c>.
        /// </summary>
        /// <seealso cref="RouteTenantBudget"/>
        public string? Day { get; init; }
        /// <summary>
        /// Gets the reservation lifetime in milliseconds. Defaults to
        /// <see cref="DefaultReservationTtl"/>;
        /// the minimum is 1.
        /// </summary>
        /// <seealso cref="RouteTenantBudget"/>
        public long ReservationTtl { get => _reservationTtl; init => _reservationTtl = Math.Max(1L, value); }

        /// <summary>
        /// Gets the tokens used, including reserved tokens.
        /// </summary>
        /// <seealso cref="RouteTenantBudget"/>
        public int TokensUsed
        {
            get
            {
                lock (_syncRoot)
                {
                    return _committedTokensUsed + _reservedTokens;
                }
            }
            internal set
            {
                lock (_syncRoot)
                {
                    _committedTokensUsed = value;
                }
            }
        }

        /// <summary>
        /// Gets the cost used in US dollars, including reserved cost.
        /// </summary>
        /// <seealso cref="RouteTenantBudget"/>
        public decimal CostUsedUsd
        {
            get
            {
                lock (_syncRoot)
                {
                    return _committedCostUsedUsd + _reservedCostUsd;
                }
            }
            internal set
            {
                lock (_syncRoot)
                {
                    _committedCostUsedUsd = value;
                }
            }
        }

        /// <summary>
        /// Gets the tokens used by finished calls, not counting reservations.
        /// </summary>
        /// <seealso cref="RouteTenantBudget"/>
        public int CommittedTokensUsed
        {
            get
            {
                lock (_syncRoot)
                {
                    return _committedTokensUsed;
                }
            }
        }

        /// <summary>
        /// Gets the tokens held by active reservations.
        /// </summary>
        /// <seealso cref="RouteTenantBudget"/>
        public int ReservedTokens
        {
            get
            {
                lock (_syncRoot)
                {
                    return _reservedTokens;
                }
            }
        }

        /// <summary>
        /// Gets the cost used by finished calls, not counting reservations.
        /// </summary>
        /// <seealso cref="RouteTenantBudget"/>
        public decimal CommittedCostUsedUsd
        {
            get
            {
                lock (_syncRoot)
                {
                    return _committedCostUsedUsd;
                }
            }
        }

        /// <summary>
        /// Gets the cost held by active reservations.
        /// </summary>
        /// <seealso cref="RouteTenantBudget"/>
        public decimal ReservedCostUsd
        {
            get
            {
                lock (_syncRoot)
                {
                    return _reservedCostUsd;
                }
            }
        }

        /// <summary>
        /// Removes reservations that have expired.
        /// </summary>
        /// <param name="nowMs">
        /// Current time in Unix milliseconds, or <c>null</c> to use the system clock.
        /// </param>
        /// <returns>
        /// The number of reservations removed.
        /// </returns>
        /// <seealso cref="RouteTenantBudget"/>
        internal int SweepExpiredReservations(long? nowMs = null)
        {
            var currentMs = nowMs ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            lock (_syncRoot)
            {
                return SweepExpiredReservationsUnsynchronized(currentMs);
            }
        }

        /// <summary>
        /// Checks whether a request fits in the remaining budget, without reserving it.
        /// </summary>
        /// <param name="tokens">
        /// Tokens the request needs. Negative values count as 0.
        /// </param>
        /// <param name="costUsd">
        /// Cost the request needs in US dollars. Negative values count as 0.
        /// </param>
        /// <param name="nowMs">
        /// Current time in Unix milliseconds, or <c>null</c> to use the system clock.
        /// </param>
        /// <returns>
        /// <c>true</c> if both the token and cost limits would still hold.
        /// </returns>
        /// <seealso cref="RouteTenantBudget"/>
        public bool CanReserve(int tokens, decimal costUsd = 0m, long? nowMs = null)
        {
            var currentMs = nowMs ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var reqTokens = Math.Max(0, tokens);
            var reqCost = Math.Max(0m, costUsd);
            lock (_syncRoot)
            {
                SweepExpiredReservationsUnsynchronized(currentMs);
                var tokenExceeded = _committedTokensUsed + _reservedTokens + reqTokens > TokenLimit;
                var costExceeded = CostLimitUsd is { } costLimit && _committedCostUsedUsd + _reservedCostUsd + reqCost > costLimit;
                return !tokenExceeded && !costExceeded;
            }
        }

        /// <summary>
        /// Reserves budget for a call that is about to start.
        /// </summary>
        /// <param name="tokens">
        /// Tokens to reserve. Negative values count as 0.
        /// </param>
        /// <param name="costUsd">
        /// Cost to reserve in US dollars. Negative values count as 0.
        /// </param>
        /// <param name="reservationId">
        /// Receives the reservation identifier, or <c>null</c> if the reservation failed.
        /// </param>
        /// <param name="explicitReservationId">
        /// An identifier to use, or <c>null</c> to generate one. An existing reservation with the
        /// same identifier is replaced.
        /// </param>
        /// <param name="nowMs">
        /// Current time in Unix milliseconds, or <c>null</c> to use the system clock.
        /// </param>
        /// <param name="ttlMs">
        /// Lifetime of this reservation in milliseconds, or <c>null</c> to use
        /// <see cref="ReservationTtl"/>.
        /// </param>
        /// <returns>
        /// <c>true</c> if the budget was reserved; <c>false</c> if the token or cost limit would be
        /// exceeded.
        /// </returns>
        /// <seealso cref="RouteTenantBudget"/>
        internal bool TryReserve(
            int tokens,
            decimal costUsd,
            out string? reservationId,
            string? explicitReservationId = null,
            long? nowMs = null,
            long? ttlMs = null)
        {
            var currentMs = nowMs ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var effectiveTtl = Math.Max(1L, ttlMs ?? ReservationTtl);
            var reqTokens = Math.Max(0, tokens);
            var reqCost = Math.Max(0m, costUsd);
            lock (_syncRoot)
            {
                SweepExpiredReservationsUnsynchronized(currentMs);
                var tokenExceeded = _committedTokensUsed + _reservedTokens + reqTokens > TokenLimit;
                var costExceeded = CostLimitUsd is { } costLimit && _committedCostUsedUsd + _reservedCostUsd + reqCost > costLimit;
                if (tokenExceeded || costExceeded)
                {
                    reservationId = null;
                    return false;
                }

                var id = string.IsNullOrWhiteSpace(explicitReservationId) ? Guid.NewGuid().ToString("n") : explicitReservationId;
                if (_reservations.Remove(id, out var existing))
                {
                    _reservedTokens -= existing.Tokens;
                    _reservedCostUsd -= existing.CostUsd;
                }
                _reservedTokens += reqTokens;
                _reservedCostUsd += reqCost;
                _reservations[id] = (reqTokens, reqCost, currentMs + effectiveTtl);
                reservationId = id;
                return true;
            }
        }

        /// <summary>
        /// Turns a reservation into real usage after the call finishes.
        /// </summary>
        /// <param name="reservationId">
        /// The reservation to settle. A <c>null</c> or blank value does nothing.
        /// </param>
        /// <param name="actualTokens">
        /// Tokens the call really used, or <c>null</c> to use the reserved amount.
        /// </param>
        /// <param name="actualCostUsd">
        /// Cost the call really had, or <c>null</c> to use the reserved amount.
        /// </param>
        /// <returns>
        /// <c>true</c> if usage is still within the limits after settling.
        /// </returns>
        /// <seealso cref="RouteTenantBudget"/>
        internal bool Settle(string? reservationId, int? actualTokens = null, decimal? actualCostUsd = null)
        {
            if (string.IsNullOrWhiteSpace(reservationId))
                return true;
            lock (_syncRoot)
            {
                if (!_reservations.Remove(reservationId, out var resv))
                    return _committedTokensUsed + _reservedTokens <= TokenLimit
                        && (CostLimitUsd is not { } limit || _committedCostUsedUsd + _reservedCostUsd <= limit);

                _reservedTokens -= resv.Tokens;
                _reservedCostUsd -= resv.CostUsd;
                var settledTokens = Math.Max(0, actualTokens ?? resv.Tokens);
                var settledCost = Math.Max(0m, actualCostUsd ?? resv.CostUsd);
                _committedTokensUsed += settledTokens;
                _committedCostUsedUsd += settledCost;

                var withinTokens = _committedTokensUsed + _reservedTokens <= TokenLimit;
                var withinCost = CostLimitUsd is not { } costLimit || _committedCostUsedUsd + _reservedCostUsd <= costLimit;
                return withinTokens && withinCost;
            }
        }

        /// <summary>
        /// Cancels a reservation and returns its budget.
        /// </summary>
        /// <param name="reservationId">
        /// The reservation to release.
        /// </param>
        /// <returns>
        /// <c>true</c> if a reservation was found and released.
        /// </returns>
        /// <seealso cref="RouteTenantBudget"/>
        internal bool Release(string? reservationId)
        {
            if (string.IsNullOrWhiteSpace(reservationId))
                return false;
            lock (_syncRoot)
            {
                if (!_reservations.Remove(reservationId, out var resv))
                    return false;
                _reservedTokens -= resv.Tokens;
                _reservedCostUsd -= resv.CostUsd;
                return true;
            }
        }

        private int SweepExpiredReservationsUnsynchronized(long currentMs)
        {
            if (_reservations.Count == 0)
                return 0;
            List<string>? expiredKeys = null;
            foreach (var kvp in _reservations)
            {
                if (kvp.Value.ExpiresAtMs <= currentMs)
                {
                    expiredKeys ??= [];
                    expiredKeys.Add(kvp.Key);
                }
            }
            if (expiredKeys is null)
                return 0;
            foreach (var key in expiredKeys)
            {
                if (_reservations.Remove(key, out var removed))
                {
                    _reservedTokens -= removed.Tokens;
                    _reservedCostUsd -= removed.CostUsd;
                }
            }
            return expiredKeys.Count;
        }
    }
}
