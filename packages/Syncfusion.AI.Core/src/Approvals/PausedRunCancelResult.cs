using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The result of <see cref="SfRunner.CancelPausedRunAsync(string, CancellationToken)"/>.
/// </summary>
/// <param name="IsSuccessful">
/// <c>true</c> when the paused run was cancelled and stored.
/// </param>
/// <param name="Reason">
/// Why the cancel failed: <c>run_not_paused</c> or <c>store_write_failed</c>. <c>null</c> on
/// success.
/// </param>
/// <param name="Update">
/// The <c>run.cancelled</c> event of a successful cancel, with the stored record in its payload.
/// <c>null</c> on failure.
/// </param>
/// <seealso cref="SfRunner"/>
public sealed record PausedRunCancelResult(bool IsSuccessful, string? Reason = null, RunUpdate? Update = null);
