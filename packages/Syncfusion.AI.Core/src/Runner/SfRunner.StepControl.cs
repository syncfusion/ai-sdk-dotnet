using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The step control members of <see cref="SfRunner"/>.
/// </summary>
/// <seealso cref="RunOptions"/>
public sealed partial class SfRunner
{
    /// <summary>
    /// Evaluates the stop conditions after a step whose tool calls all have results. Yields the
    /// closing updates when the run ended
    /// here: completed because a condition is true, or failed because a condition threw. The run's
    /// <c>StopWhen</c> replaces the
    /// runner's; with neither, <c>IsStepCount(20)</c> applies and warns when it stops the run.
    /// </summary>
    private async IAsyncEnumerable<RunUpdate> StopIfRequestedAsync(RunState run, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var configured = run.StopWhen ?? _stopWhen;
        var conditions = configured ?? [StopConditions.IsStepCount(DefaultStopSteps)];
        if (conditions.Count == 0) yield break;
        var stop = false;
        Exception? thrown = null;
        try
        {
            var record = run.ToRecord(RunStatus.Running);
            var context = new StopConditionContext(RunSteps.From(record), RunSteps.Usage(record), run.RuntimeContext);
            var results = await Task.WhenAll(conditions.Select(async condition => await condition(context).ConfigureAwait(false))).ConfigureAwait(false);
            stop = results.Any(result => result);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            thrown = ex;
        }
        if (thrown is not null)
        {
            FailHook(run, "stopWhen", thrown);
            foreach (var u in FlushPendingUpdates(run))
                yield return u;
            yield return EmitUpdate(run, RunUpdateEventKinds.RunFailed, new { record = Fail(run, RunFailureKind.ModelError) });
            yield break;
        }
        if (!stop) yield break;
        if (configured is null)
        {
            var index = run.Spans.FindLastIndex(IsStepSpan);
            if (index >= 0)
            {
                var span = run.Spans[index];
                var attributes = span.Attributes is null ? new Dictionary<string, string>(StringComparer.Ordinal) : new Dictionary<string, string>(span.Attributes, StringComparer.Ordinal);
                attributes["sf.ai.warning"] = SpanWarnings.Append(attributes.GetValueOrDefault("sf.ai.warning"), "default_step_limit_reached");
                run.Spans[index] = span with { Attributes = attributes };
            }
        }
        _paused.TryRemove(run.Id, out _);
        run.Attributes["sf.ai.stopped_by"] = "stop-condition";
        foreach (var u in FlushPendingUpdates(run))
            yield return u;
        run.TerminalStatus = RunStatus.Completed;
        var completed = run.ToRecord(RunStatus.Completed);
        await PersistCompletedRunToStoreAsync(completed, run.Messages.Skip(run.PromptIndex).ToList(), cancellationToken).ConfigureAwait(false);
        yield return EmitUpdate(run, RunUpdateEventKinds.RunCompleted, new { record = completed });
    }

    /// <summary>
    /// R7.8: calls <c>PrepareStep</c> before a model call and keeps what it returned for that call.
    /// A throw fails the run with
    /// <c>runner.step_hook_failed</c>; the caller then ends the run, and the thrown value reaches a
    /// <c>GenerateAsync</c> or <c>Stream</c> caller unchanged.
    /// </summary>
    private async Task<bool> PrepareStepAsync(RunState run, CancellationToken cancellationToken)
    {
        run.StepOverride = null;
        if (run.PrepareStep is not { } hook) return true;
        try
        {
            var record = run.ToRecord(RunStatus.Running);
            var result = await hook(new PrepareStepEvent(run.Spans.Count(IsStepSpan), RunSteps.From(record), CallbackMessages(run), CallbackModelOf(run), run.RuntimeContext, run.ToolsContext)).ConfigureAwait(false);
            if (result is null) return true;
            if (result.RuntimeContext is not null) run.RuntimeContext = result.RuntimeContext;
            if (result.ToolsContext is not null) run.ToolsContext = result.ToolsContext;
            run.StepOverride = result;
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            FailHook(run, "prepareStep", ex);
            return false;
        }
    }

    /// <summary>
    /// Records a throwing hook: <c>runner.step_hook_failed</c> on the run, and the thrown value for
    /// the caller of <c>GenerateAsync</c> or <c>Stream</c>.
    /// </summary>
    private void FailHook(RunState run, string hook, Exception thrown, string? toolName = null)
    {
        if (_thrownSink.Value is { } sink) sink.Value = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(thrown);
        var subject = toolName is null ? $"The {hook} hook" : $"The {hook} hook of tool '{toolName}'";
        run.Attributes["sf.ai.error.code"] = AIErrorCodes.RunnerStepHookFailed;
        run.RunError = new RunError(AIErrorCodes.RunnerStepHookFailed, ModelErrorText.RecordErrorMessage($"{subject} failed: {thrown.Message}", $"{subject} failed."));
    }
}
