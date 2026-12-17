using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Governance;

/// <summary>
/// Stores runs and scheduled runs.
/// </summary>
/// <seealso cref="RunRecord"/>
internal interface IRunStore
{
    /// <summary>
    /// Saves or replaces a run.
    /// </summary>
    /// <param name="run">
    /// The run to save.
    /// </param>
    /// <param name="cancellationToken">
    /// Cancels the operation.
    /// </param>
    Task SaveRunAsync(RunRecord run, CancellationToken cancellationToken = default);
    /// <summary>
    /// Gets a run by identifier.
    /// </summary>
    /// <param name="id">
    /// The run identifier.
    /// </param>
    /// <param name="cancellationToken">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// The run, or <c>null</c> if none exists.
    /// </returns>
    Task<RunRecord?> GetRunAsync(string id, CancellationToken cancellationToken = default);
    /// <summary>
    /// Saves a scheduled run.
    /// </summary>
    /// <param name="schedule">
    /// The schedule to save.
    /// </param>
    /// <param name="cancellationToken">
    /// Cancels the operation.
    /// </param>
    Task SaveScheduleAsync(ScheduleRecord schedule, CancellationToken cancellationToken = default);
    /// <summary>
    /// Gets all scheduled runs.
    /// </summary>
    /// <param name="cancellationToken">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// The schedules, possibly empty.
    /// </returns>
    Task<IReadOnlyList<ScheduleRecord>> GetSchedulesAsync(CancellationToken cancellationToken = default);
}
