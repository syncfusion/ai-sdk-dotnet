using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Channels;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// Decides whether a settled run returns its result or throws.
/// </summary>
internal static class RunSettler
{
    /// <summary>
    /// Returns the result, or throws for a cancelled run, a provider or limit failure, and an
    /// <c>instructions</c> or step hook failure.
    /// </summary>
    public static RunResult Settle(RunResult result, System.Runtime.ExceptionServices.ExceptionDispatchInfo? thrown, CancellationToken cancellationToken)
    {
        if (result.Status == RunStatus.Cancelled) throw new RunCanceledException(result, cancellationToken);
        var error = result.Error;
        if (error is null) return result;
        if (error.Code is AIErrorCodes.RunnerInstructionsFailed or AIErrorCodes.RunnerStepHookFailed)
        {
            thrown?.Throw();
            throw error;
        }
        if (error.Code.StartsWith("provider.", StringComparison.Ordinal)
            || result.Record.FailureReason is RunFailureKind.Timeout or RunFailureKind.QuotaExceeded) throw error;
        return result;
    }
}
