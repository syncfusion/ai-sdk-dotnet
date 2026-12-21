namespace Syncfusion.AI.Contract;

/// <summary>
/// Runs a prompt and returns its run record. Diagnostics replay takes one as a parameter and the
/// caller wraps the Core
/// runner in it, so Diagnostics does not depend on Core.
/// </summary>
/// <seealso cref="RunStatus"/>
public interface IRunExecutor
{
    /// <summary>
    /// Runs the prompt.
    /// </summary>
    /// <param name="prompt">
    /// The user message to run.
    /// </param>
    /// <param name="cancellationToken">
    /// Cancels the run.
    /// </param>
    /// <returns>
    /// The run record.
    /// </returns>
    /// <seealso cref="IRunExecutor"/>
    /// <seealso cref="RunRecord"/>
    Task<RunRecord> RunAsync(string prompt, CancellationToken cancellationToken = default);
}
