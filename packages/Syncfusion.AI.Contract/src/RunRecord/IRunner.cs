namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// Starts and resumes agent runs.
    /// </summary>
    /// <seealso cref="RunRecord"/>
    public interface IRunner
    {
        /// <summary>
        /// Starts a run for the given user text.
        /// </summary>
        /// <param name="userText">
        /// The user's request.
        /// </param>
        /// <param name="cancellationToken">
        /// Cancels the run.
        /// </param>
        /// <returns>
        /// The finished or paused run record.
        /// </returns>
        /// <seealso cref="IRunner"/>
        /// <seealso cref="RunRecord"/>
        Task<RunRecord> RunAsync(string userText, CancellationToken cancellationToken = default);
        /// <summary>
        /// Starts a run that is not recorded in the conversation store (for example an inline
        /// editor draft).
        /// </summary>
        /// <param name="userText">
        /// The user's request.
        /// </param>
        /// <param name="cancellationToken">
        /// Cancels the run.
        /// </param>
        /// <returns>
        /// The finished or paused run record.
        /// </returns>
        /// <seealso cref="IRunner"/>
        /// <seealso cref="RunRecord"/>
        Task<RunRecord> RunEphemeralAsync(string userText, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException("This runner does not support ephemeral runs.");
        /// <summary>
        /// Starts a run and yields its events as they happen, so a caller can show progress during
        /// the run. The last event
        /// of a run carries the final <see cref="RunRecord"/> in its payload.
        /// </summary>
        /// <param name="userText">
        /// The user's request.
        /// </param>
        /// <param name="cancellationToken">
        /// Cancels the run.
        /// </param>
        /// <returns>
        /// The events of the run.
        /// </returns>
        /// <exception cref="NotSupportedException">
        /// The runner cannot stream. This is the default; the call throws before any event.
        /// </exception>
        /// <seealso cref="IRunner"/>
        /// <seealso cref="RunUpdate"/>
        IAsyncEnumerable<RunUpdate> RunStreamingAsync(string userText, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException("This runner does not support streaming runs.");
        /// <summary>
        /// Resumes a run that is waiting for a tool approval and yields its events as they happen.
        /// The last event carries the
        /// final <see cref="RunRecord"/> in its payload.
        /// </summary>
        /// <param name="runId">
        /// Identifier of the paused run.
        /// </param>
        /// <param name="toolCallId">
        /// Identifier of the call waiting for a decision.
        /// </param>
        /// <param name="decision">
        /// Whether the call is approved or denied.
        /// </param>
        /// <param name="cancellationToken">
        /// Cancels the run.
        /// </param>
        /// <returns>
        /// The events of the resumed run.
        /// </returns>
        /// <exception cref="NotSupportedException">
        /// The runner cannot stream. This is the default; the call throws before any event.
        /// </exception>
        /// <seealso cref="IRunner"/>
        /// <seealso cref="RunUpdate"/>
        IAsyncEnumerable<RunUpdate> ResumeStreamingAsync(string runId, string toolCallId, ApprovalDecision decision, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException("This runner does not support streaming runs.");
        /// <summary>
        /// Resumes a run that is waiting for a tool approval.
        /// </summary>
        /// <param name="runId">
        /// Identifier of the paused run.
        /// </param>
        /// <param name="toolCallId">
        /// Identifier of the call waiting for a decision.
        /// </param>
        /// <param name="decision">
        /// Whether the call is approved or denied.
        /// </param>
        /// <param name="cancellationToken">
        /// Cancels the run.
        /// </param>
        /// <returns>
        /// The updated run record.
        /// </returns>
        /// <seealso cref="IRunner"/>
        /// <seealso cref="RunRecord"/>
        Task<RunRecord> ResumeAsync(string runId, string toolCallId, ApprovalDecision decision, CancellationToken cancellationToken = default);
        /// <summary>
        /// Runs one tool that a person chose in the interface (for example an A2UI button) as a new
        /// run, under the same
        /// gates as a tool the model asked for. A tool that needs approval pauses the run; decide
        /// it with <see cref="ResumeAsync"/>.
        /// </summary>
        /// <param name="action">
        /// The tool and its arguments.
        /// </param>
        /// <param name="threadId">
        /// The conversation thread, or <c>null</c>. Defaults to <c>null</c>.
        /// </param>
        /// <param name="cancellationToken">
        /// Cancels the run.
        /// </param>
        /// <returns>
        /// The finished or paused run record.
        /// </returns>
        /// <exception cref="NotSupportedException">
        /// The runner cannot run a tool on its own. This is the default.
        /// </exception>
        /// <seealso cref="IRunner"/>
        /// <seealso cref="RunRecord"/>
        /// <seealso cref="ToolActionRequest"/>
        Task<RunRecord> RunToolActionAsync(ToolActionRequest action, string? threadId = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException("This runner does not support tool actions.");
    }
}
