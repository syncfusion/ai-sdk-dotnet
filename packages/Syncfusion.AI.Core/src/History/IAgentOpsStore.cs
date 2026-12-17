using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// Stores runs, gaps, cache entries, schedules and run events.
/// </summary>
/// <seealso cref="RunRecord"/>
internal interface IAgentOpsStore
{
    /// <summary>
    /// Saves or replaces a run.
    /// </summary>
    /// <param name="run">
    /// The run to save.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    Task SaveRunAsync(RunRecord run, CancellationToken ct = default);
    /// <summary>
    /// Gets a run.
    /// </summary>
    /// <param name="runId">
    /// Run identifier.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// The run, or <c>null</c> if it does not exist.
    /// </returns>
    Task<RunRecord?> GetRunAsync(string runId, CancellationToken ct = default);
    /// <summary>
    /// Finds runs, newest first.
    /// </summary>
    /// <param name="threadId">
    /// Only runs of this thread, or <c>null</c> for any. Defaults to <c>null</c>.
    /// </param>
    /// <param name="scope">
    /// Only runs of this scope, or <c>null</c> for any. Defaults to <c>null</c>.
    /// </param>
    /// <param name="limit">
    /// Maximum runs to return. Defaults to 50.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// The matching runs.
    /// </returns>
    Task<IReadOnlyList<RunRecord>> QueryRunsAsync(string? threadId = null, string? scope = null, int limit = 50, CancellationToken ct = default);
    /// <summary>
    /// Saves a scheduled run.
    /// </summary>
    /// <param name="schedule">
    /// The schedule to save.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    Task SaveScheduleAsync(ScheduleRecord schedule, CancellationToken ct = default);
    /// <summary>
    /// Gets scheduled runs.
    /// </summary>
    /// <param name="scope">
    /// Only schedules of this scope, or <c>null</c> for any. Defaults to <c>null</c>.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// The matching schedules.
    /// </returns>
    Task<IReadOnlyList<ScheduleRecord>> GetSchedulesAsync(string? scope = null, CancellationToken ct = default);
    /// <summary>
    /// Appends an event to a run's event stream.
    /// </summary>
    /// <param name="runEvent">
    /// The event to append.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    Task AppendRunEventAsync(RunEventRecord runEvent, CancellationToken ct = default);
    /// <summary>
    /// Gets the events of a run that came after a given position.
    /// </summary>
    /// <param name="runId">
    /// Run identifier.
    /// </param>
    /// <param name="afterSequenceNumber">
    /// Return only events with a larger sequence number.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// The events, in order.
    /// </returns>
    Task<IReadOnlyList<RunEventRecord>> GetRunEventsAfterAsync(string runId, long afterSequenceNumber, CancellationToken ct = default);
    /// <summary>
    /// Deletes runs and cache entries that have passed their retention period.
    /// </summary>
    /// <param name="nowUtc">
    /// The current time, in UTC.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// The number of items deleted.
    /// </returns>
    Task<int> PruneExpiredAsync(DateTimeOffset nowUtc, CancellationToken ct = default);
}
