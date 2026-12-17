using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// Hooks that let a host react to a run without reading its stream. Each is awaited before the run
/// continues, so a slow callback slows the run.
/// The runner-level and the per-run callbacks both fire, runner first. Order: <c>OnStart</c>, then
/// per step <c>OnStepStart</c>, the tool callbacks and
/// <c>OnStepEnd</c>, then <c>OnEnd</c> or <c>OnError</c>. A callback that throws never fails the
/// run: the error goes to <c>OnError</c> and the run
/// records the warning <c>callback_failed</c>.
/// </summary>
/// <seealso cref="RunErrorEvent"/>
/// <seealso cref="RunStartEvent"/>
/// <seealso cref="StepStartEvent"/>
public sealed record UpdateHandler
{
    /// <summary>
    /// Every update, in order, before it reaches the consumer.
    /// </summary>
    /// <seealso cref="UpdateHandler"/>
    public Func<RunUpdate, CancellationToken, ValueTask>? OnChunk { get; init; }

    /// <summary>
    /// A step that ended: after its tool results, or at once for a step without tools.
    /// </summary>
    /// <seealso cref="UpdateHandler"/>
    public Func<RunStep, CancellationToken, ValueTask>? OnStepEnd { get; init; }

    /// <summary>
    /// Once, after the <c>run.completed</c> update.
    /// </summary>
    /// <seealso cref="UpdateHandler"/>
    public Func<RunResult, CancellationToken, ValueTask>? OnEnd { get; init; }

    /// <summary>
    /// Once, after <c>run.failed</c>, or when the run throws.
    /// </summary>
    /// <seealso cref="UpdateHandler"/>
    public Func<RunErrorEvent, CancellationToken, ValueTask>? OnError { get; init; }

    /// <summary>
    /// Once, when the run starts.
    /// </summary>
    /// <seealso cref="UpdateHandler"/>
    public Func<RunStartEvent, CancellationToken, ValueTask>? OnStart { get; init; }

    /// <summary>
    /// At the start of each step, before its model call.
    /// </summary>
    /// <seealso cref="UpdateHandler"/>
    public Func<StepStartEvent, CancellationToken, ValueTask>? OnStepStart { get; init; }

    /// <summary>
    /// When a tool handler starts. Not called for an unknown tool, invalid input or a denied call.
    /// </summary>
    /// <seealso cref="UpdateHandler"/>
    public Func<ToolExecutionStartEvent, CancellationToken, ValueTask>? OnToolExecutionStart { get; init; }

    /// <summary>
    /// When a tool handler ends, with its output or its error.
    /// </summary>
    /// <seealso cref="UpdateHandler"/>
    public Func<ToolExecutionEndEvent, CancellationToken, ValueTask>? OnToolExecutionEnd { get; init; }
}
