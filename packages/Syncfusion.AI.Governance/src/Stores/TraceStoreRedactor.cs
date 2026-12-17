using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Governance;

/// <summary>
/// Wraps a run repository so every saved run is redacted first. Pass-through when
/// redaction is off.
/// </summary>
/// <param name="inner">
/// The repository that stores the redacted runs.
/// </param>
/// <param name="pipeline">
/// Redacts each run before it is saved.
/// </param>
internal sealed class TraceStoreRedactor(IRunStore inner, SfGuardrails pipeline) : IRunStore
{
    /// <inheritdoc/>
    /// <param name="run">
    /// The run to save.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    public Task SaveRunAsync(RunRecord run, CancellationToken ct = default) =>
        inner.SaveRunAsync(pipeline.IsTraceStoreRedactionEnabled ? pipeline.RedactRunForTraceStore(run) : run, ct);

    /// <inheritdoc/>
    /// <param name="id">
    /// The run identifier.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    public Task<RunRecord?> GetRunAsync(string id, CancellationToken ct = default) => inner.GetRunAsync(id, ct);

    /// <inheritdoc/>
    public Task SaveScheduleAsync(ScheduleRecord schedule, CancellationToken cancellationToken = default) =>
        inner.SaveScheduleAsync(schedule, cancellationToken);

    /// <inheritdoc/>
    public Task<IReadOnlyList<ScheduleRecord>> GetSchedulesAsync(CancellationToken cancellationToken = default) =>
        inner.GetSchedulesAsync(cancellationToken);
}
