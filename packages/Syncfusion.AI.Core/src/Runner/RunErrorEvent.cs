using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// What <c>OnError</c> receives: the failed run's record and reason, or the exception that was
/// thrown.
/// </summary>
/// <param name="Record">
/// The failed run's record, or <c>null</c> when an exception was thrown.
/// </param>
/// <param name="FailureReason">
/// Why the run failed, or <c>null</c>.
/// </param>
/// <param name="Error">
/// The exception, or <c>null</c> when the run failed.
/// </param>
/// <seealso cref="UpdateHandler"/>
public sealed record RunErrorEvent(RunRecord? Record, RunFailureKind? FailureReason, Exception? Error);
