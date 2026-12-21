// Coded SDK errors. Every code is listed in contract/schema/error-codes.json;
// a test fails when source throws a code that is missing there.

namespace Syncfusion.AI.Contract;

/// <summary>
/// Thrown by <c>GenerateAsync</c> and <c>Stream(...).Result</c> when the run was cancelled.
/// <c>catch (OperationCanceledException)</c> catches it.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Core;
///
/// var turn = new ModelTurn(Text: "Rome.", TokenCounts: new ModelTokenCounts(12, 3));
/// var runner = new SfRunner(new DelegateProvider { Complete = (messages, tools, ct) =&gt;
/// Task.FromResult(turn) });
/// using var cts = new CancellationTokenSource();
/// await cts.CancelAsync();
/// try
/// {
///     await runner.GenerateAsync("Capital of Italy?", cancellationToken: cts.Token);
/// }
/// catch (RunCanceledException e)
/// {
///     Console.WriteLine($"{e.Code} {e.Result.Status}"); // runner.aborted Cancelled
/// }
/// </code>
/// </example>
/// <seealso cref="CredentialRedactor"/>
public sealed class RunCanceledException : OperationCanceledException
{
    /// <summary>
    /// Creates the exception.
    /// </summary>
    /// <param name="result">
    /// The cancelled run's result.
    /// </param>
    /// <param name="cancellationToken">
    /// The token that cancelled the run.
    /// </param>
    /// <seealso cref="RunResult"/>
    public RunCanceledException(RunResult result, CancellationToken cancellationToken)
        : base("The run was cancelled.", cancellationToken)
    {
        Result = result;
    }

    /// <summary>
    /// The stable error code, <c>runner.aborted</c>.
    /// </summary>
    /// <seealso cref="RunCanceledException"/>
    /// <seealso cref="AIErrorCodes"/>
    public string Code => AIErrorCodes.RunnerAborted;

    /// <summary>
    /// The result of the cancelled run.
    /// </summary>
    /// <seealso cref="RunCanceledException"/>
    /// <seealso cref="RunResult"/>
    public RunResult Result { get; }
}
