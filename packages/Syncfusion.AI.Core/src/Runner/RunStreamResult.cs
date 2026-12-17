using System.Text.Json;
using System.Threading.Channels;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// What <c>SfRunner.Stream</c> returns: the updates, the text alone, and the final result of one
/// shared run. The run starts on the
/// first read of any of them. Each of <see cref="Updates"/> and <see cref="TextStream"/> can be
/// read once; a second read throws
/// <c>InvalidOperationException</c>.
/// </summary>
/// <remarks>
/// Shortcut: each view keeps an unbounded buffer, so a view that is never read holds every item
/// until the run ends.
/// <para>
/// Use this style when several consumers need the same run (text for a screen, the result for
/// logging). For one reader of the raw updates, <see cref="SfRunner.RunStreamingAsync"/> is
/// simpler. The views are fed in the order the run produced its updates.
/// </para>
/// <para>
/// <see cref="Result"/> completes when the run ends or pauses for approval. It carries the final
/// usage and finish reason, and has <c>IsPaused</c> set for a pause. A cancelled run makes it
/// throw <c>RunCanceledException</c>, and a provider or limit failure makes it throw
/// <c>AIException</c>. If the run itself throws while streaming, every view and
/// <see cref="Result"/> fail with that exception.
/// </para>
/// <para>
/// The run does not stop when you stop reading: to abandon it, cancel the token passed to
/// <see cref="SfRunner.Stream"/>. Reading a view a second time throws
/// <c>InvalidOperationException</c>.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Core;
///
/// var turn = new ModelTurn(Text: "Rome.");
/// var runner = new SfRunner(new DelegateProvider { Complete = (messages, tools, ct) =&gt;
/// Task.FromResult(turn) });
///
/// RunStreamResult stream = runner.Stream("Capital of Italy?");
/// var result = await stream.Result;
/// Console.WriteLine(result.Text); // Rome.
/// </code>
/// </example>
/// <seealso cref="SfRunner"/>
/// <seealso cref="SfRunner.Stream"/>
/// <seealso cref="SfRunner.RunStreamingAsync"/>
public sealed class RunStreamResult
{
    private readonly Func<IAsyncEnumerable<RunUpdate>> _source;
    private readonly RunResultCollector _collector;
    private readonly Func<System.Runtime.ExceptionServices.ExceptionDispatchInfo?> _thrown;
    private readonly CancellationToken _cancellationToken;
    private readonly bool _hideStepUpdates;
    private readonly RunEventBuilder _events;
    private readonly Channel<RunEvent> _full = Channel.CreateUnbounded<RunEvent>();
    private readonly Channel<RunUpdate> _updates = Channel.CreateUnbounded<RunUpdate>();
    private readonly Channel<string> _texts = Channel.CreateUnbounded<string>();
    private readonly TaskCompletionSource<RunResult> _result = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Channel<StructuredPartialJson> _partials = Channel.CreateUnbounded<StructuredPartialJson>();
    private readonly Channel<StructuredPartialJson> _elements = Channel.CreateUnbounded<StructuredPartialJson>();
    private readonly TaskCompletionSource<JsonElement?> _output = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource<RunResult> _unsettled = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly OutputSchema? _outputSpec;
    private readonly List<string>? _arrays;
    private int _started;
    private int _updatesTaken;
    private int _textTaken;
    private int _fullTaken;
    private int _partialsTaken;
    private int _elementsTaken;

    internal RunStreamResult(Func<IAsyncEnumerable<RunUpdate>> source, RunResultCollector collector,
        Func<System.Runtime.ExceptionServices.ExceptionDispatchInfo?> thrown, CancellationToken cancellationToken, bool hideStepUpdates = false, OutputSchema? output = null)
    {
        _outputSpec = output;
        if (output is { Kind: OutputKind.Object or OutputKind.Array, SchemaJson: { } schemaJson })
        {
            using var schema = JsonDocument.Parse(schemaJson);
            _arrays = StructuredStream.ArrayProperties(schema.RootElement);
        }
        // A caller that never awaits OutputAsync must not leave an unobserved task exception
        // behind.
        _result.Task.ContinueWith(static t => _ = t.Exception, CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default);
        _unsettled.Task.ContinueWith(static t => _ = t.Exception, CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default);
        _output.Task.ContinueWith(static t => _ = t.Exception, CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default);
        _hideStepUpdates = hideStepUpdates;
        _events = new RunEventBuilder(collector);
        _source = source;
        _collector = collector;
        _thrown = thrown;
        _cancellationToken = cancellationToken;
    }

    private void Start()
    {
        if (Interlocked.Exchange(ref _started, 1) != 0) return;
        _ = Task.Run(async () =>
        {
            var attempt = _arrays is null ? null : new StructuredAttempt(1, _arrays);
            var modelSpanClosed = false;
            try
            {
                await foreach (var update in _source().ConfigureAwait(false))
                {
                    _collector.Observe(update);
                    foreach (var runEvent in _events.Next(update)) await _full.Writer.WriteAsync(runEvent).ConfigureAwait(false);
                    if (attempt is not null)
                    {
                        if (update.EventKind == RunUpdateEventKinds.SpanRecorded)
                        {
                            if (update.Payload.GetProperty("span").GetProperty("kind").GetString() == "model") modelSpanClosed = true;
                        }
                        else if (update.EventKind == RunUpdateEventKinds.TextDelta && update.Payload.TryGetProperty("text", out var raw)
                            && raw.ValueKind == JsonValueKind.String && raw.GetString() is { Length: > 0 } chunk)
                        {
                            if (modelSpanClosed && attempt.HasText)
                                attempt = new StructuredAttempt(attempt.Attempt + 1, _arrays!);
                            modelSpanClosed = false;
                            foreach (var item in attempt.Push(chunk))
                            {
                                if (item is StructuredElementUpdate element)
                                {
                                    await _full.Writer.WriteAsync(new ElementEvent(element.Attempt, element.AfterChunk, element.Path, element.Index, element.Value.Element)).ConfigureAwait(false);
                                    await _elements.Writer.WriteAsync(element.Value).ConfigureAwait(false);
                                }
                                else if (item is StructuredPartialUpdate partial)
                                {
                                    await _full.Writer.WriteAsync(new PartialOutputEvent(partial.Attempt, partial.AfterChunk, partial.Value.Element, partial.Value.CompletePaths)).ConfigureAwait(false);
                                    await _partials.Writer.WriteAsync(partial.Value).ConfigureAwait(false);
                                }
                            }
                        }
                    }
                    if (!(_hideStepUpdates && update.EventKind is RunUpdateEventKinds.StepStarted or RunUpdateEventKinds.StepFinished
                        or RunUpdateEventKinds.ToolInputStart or RunUpdateEventKinds.ToolInputDelta or RunUpdateEventKinds.ToolInputEnd))
                        await _updates.Writer.WriteAsync(update).ConfigureAwait(false);
                    if (update.EventKind == RunUpdateEventKinds.TextDelta
                        && update.Payload.TryGetProperty("text", out var text) && text.ValueKind == JsonValueKind.String && text.GetString() is { Length: > 0 } piece)
                        await _texts.Writer.WriteAsync(piece).ConfigureAwait(false);
                }
                LastAttemptText = attempt?.Text;
                _updates.Writer.TryComplete();
                _texts.Writer.TryComplete();
                _full.Writer.TryComplete();
                _partials.Writer.TryComplete();
                _elements.Writer.TryComplete();
                try
                {
                    var collected = _collector.Result();
                    _unsettled.TrySetResult(collected);
                    var settled = RunSettler.Settle(collected, _thrown(), _cancellationToken);
                    _result.TrySetResult(settled);
                    if (settled.Error is { } failure) _output.TrySetException(failure);
                    else _output.TrySetResult(_outputSpec is null or { Kind: OutputKind.Text } ? null : settled.Output);
                }
                catch (Exception rejection)
                {
                    _unsettled.TrySetException(rejection);
                    _result.TrySetException(rejection);
                    _output.TrySetException(rejection is RunCanceledException ? new AIException("The run was cancelled.", AIErrorCodes.RunnerAborted) : rejection);
                }
            }
            catch (Exception error)
            {
                _updates.Writer.TryComplete(error);
                _texts.Writer.TryComplete(error);
                _full.Writer.TryComplete(error);
                _partials.Writer.TryComplete();
                _elements.Writer.TryComplete();
                _unsettled.TrySetException(error);
                _result.TrySetException(error);
                _output.TrySetException(error);
            }
        });
    }

    /// <summary>
    /// The updates of the run, as <c>RunStreamingAsync</c> yields them. Readable once.
    /// </summary>
    /// <seealso cref="RunStreamResult"/>
    public IAsyncEnumerable<RunUpdate> Updates
    {
        get
        {
            if (Interlocked.Exchange(ref _updatesTaken, 1) != 0) throw new InvalidOperationException("The updates of a stream can be read only once.");
            Start();
            return _updates.Reader.ReadAllAsync();
        }
    }

    /// <summary>
    /// The typed events of the run, in order: <c>StartEvent</c>, steps, deltas, and one of
    /// <c>FinishEvent</c>, <c>AbortEvent</c> or <c>ErrorEvent</c>. Readable once.
    /// </summary>
    /// <seealso cref="RunStreamResult"/>
    public IAsyncEnumerable<RunEvent> FullStream
    {
        get
        {
            if (Interlocked.Exchange(ref _fullTaken, 1) != 0) throw new InvalidOperationException("The full stream of a stream can be read only once.");
            Start();
            return _full.Reader.ReadAllAsync();
        }
    }

    /// <summary>
    /// The text of the answer, piece by piece. Its concatenation equals <c>RunResult.Text</c>.
    /// Readable once.
    /// </summary>
    /// <seealso cref="RunStreamResult"/>
    public IAsyncEnumerable<string> TextStream
    {
        get
        {
            if (Interlocked.Exchange(ref _textTaken, 1) != 0) throw new InvalidOperationException("The text stream of a stream can be read only once.");
            Start();
            return _texts.Reader.ReadAllAsync();
        }
    }

    /// <summary>
    /// The structured answer so far, one snapshot per change, for a run whose output is
    /// <see cref="Output.Object(string, string?, string?)"/> or <see cref="Output.Array"/>.
    /// It ends without a value for text, choice and JSON output, and ends normally when the run
    /// fails or is cancelled. Values are untrusted. Readable once.
    /// </summary>
    /// <seealso cref="RunStreamResult"/>
    public IAsyncEnumerable<StructuredPartialJson> PartialOutput
    {
        get
        {
            if (Interlocked.Exchange(ref _partialsTaken, 1) != 0) throw new InvalidOperationException("The partial output of a stream can be read only once.");
            Start();
            return _partials.Reader.ReadAllAsync();
        }
    }

    /// <summary>
    /// Each finished item of every array property of the structured answer, in completion order
    /// (for <see cref="Output.Array"/>, the items of <c>elements</c>).
    /// It ends without a value for text, choice and JSON output, and ends normally when the run
    /// fails or is cancelled. Values are untrusted. Readable once.
    /// </summary>
    /// <seealso cref="RunStreamResult"/>
    public IAsyncEnumerable<StructuredPartialJson> Elements
    {
        get
        {
            if (Interlocked.Exchange(ref _elementsTaken, 1) != 0) throw new InvalidOperationException("The elements of a stream can be read only once.");
            Start();
            return _elements.Reader.ReadAllAsync();
        }
    }

    /// <summary>
    /// The validated final answer, equal to <c>Output</c>, or <c>null</c> for a
    /// text run. Awaitable any number of times with the same outcome.
    /// It throws <c>AIException</c> with <c>structured.output_invalid</c> when the answer is
    /// invalid after the repair turn, <c>runner.aborted</c> when the run is cancelled, and the
    /// run's failure otherwise.
    /// Reading it starts the run.
    /// </summary>
    /// <param name="cancellationToken">
    /// Ends the wait with <c>OperationCanceledException</c>. It does not cancel the run.
    /// </param>
    /// <returns>
    /// The answer.
    /// </returns>
    /// <seealso cref="RunStreamResult"/>
    public Task<JsonElement?> OutputAsync(CancellationToken cancellationToken = default)
    {
        Start();
        return _output.Task.WaitAsync(cancellationToken);
    }

    /// <summary>
    /// The result as the collector has it, before <see cref="RunSettler"/> decides whether to
    /// throw. Used by the structured streaming wrapper.
    /// </summary>
    internal Task<RunResult> Unsettled
    {
        get
        {
            Start();
            return _unsettled.Task;
        }
    }

    /// <summary>
    /// The text of the last parser attempt, or <c>null</c> when the output is not an object or
    /// array. Set before the views complete.
    /// </summary>
    internal string? LastAttemptText { get; private set; }

    /// <summary>
    /// Completes with the result when the run ends or pauses. Reading it starts the run.
    /// </summary>
    /// <seealso cref="RunStreamResult"/>
    public Task<RunResult> Result
    {
        get
        {
            Start();
            return _result.Task;
        }
    }
}
