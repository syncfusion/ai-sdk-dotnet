using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The live turn members of <see cref="SfRunner"/>.
/// </summary>
/// <seealso cref="RunOptions"/>
public sealed partial class SfRunner
{
    private sealed class TurnOutcomeBox
    {
        public (ModelTurn Turn, bool Cancelled, RunFailureKind? FailedReason) Outcome { get; set; }
    }

    /// <summary>
    /// Runs one model turn. With <c>reasoningEvents</c> on, the reasoning the model function
    /// reports through
    /// <see cref="ReasoningStreamScope"/> is yielded while the model is still answering, and any
    /// open block is ended when the call
    /// finishes, fails or is cancelled.
    /// </summary>
    private async IAsyncEnumerable<RunUpdate> ExecuteModelTurnLiveAsync(RunState run, TurnOutcomeBox box, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        run.ReasoningStreamedLive = false;
        var liveText = CanStreamLive(run);
        if (!_reasoningEvents && !liveText)
        {
            // The model cannot stream, so it reports no tool input either.
            box.Outcome = await ExecuteModelTurnWithFailoverAsync(run, cancellationToken).ConfigureAwait(false);
            yield break;
        }

        // One channel carries reasoning and text in the order the model produced them.
        var channel = System.Threading.Channels.Channel.CreateUnbounded<(string Kind, object Payload)>();
        string? openBlock = null;
        void Delta(string text)
        {
            if (openBlock is null)
            {
                run.ReasoningBlocks++;
                openBlock = $"{run.Id}-reasoning-{run.ReasoningBlocks}";
                channel.Writer.TryWrite((RunUpdateEventKinds.ReasoningStart, new { id = openBlock }));
            }
            run.ReasoningStreamedLive = true;
            MarkFirstPiece(run);
            channel.Writer.TryWrite((RunUpdateEventKinds.ReasoningDelta, new { id = openBlock, text }));
        }
        void End()
        {
            if (openBlock is null) return;
            var id = openBlock;
            openBlock = null;
            channel.Writer.TryWrite((RunUpdateEventKinds.ReasoningEnd, new { id }));
        }
        void Text(string text)
        {
            End();
            channel.Writer.TryWrite((RunUpdateEventKinds.TextDelta, new { text }));
        }
        void InputStart(string id, string toolName)
        {
            MarkFirstPiece(run);
            channel.Writer.TryWrite((RunUpdateEventKinds.ToolInputStart, new { id, toolName }));
        }
        void InputDelta(string id, string delta) => channel.Writer.TryWrite((RunUpdateEventKinds.ToolInputDelta, new { id, delta }));
        void InputEnd(string id) => channel.Writer.TryWrite((RunUpdateEventKinds.ToolInputEnd, new { id }));

        Task<(ModelTurn Turn, bool Cancelled, RunFailureKind? FailedReason)> turnTask;
        // The scopes exist only when their events are on, so a client is not asked to stream just
        // for text.
        using (_reasoningEvents ? ReasoningStreamScope.Enter(Delta, End) : null)
        using (run.ShouldEmitStepEvents && liveText ? ToolInputStreamScope.Enter(InputStart, InputDelta, InputEnd) : null)
        {
            run.LiveText = liveText ? Text : null;
            turnTask = ExecuteModelTurnWithFailoverAsync(run, cancellationToken);
        }
        // Close the block before the channel completes, so a model error or a cancel never leaves a
        // started block unended.
        _ = turnTask.ContinueWith(_ => { End(); channel.Writer.TryComplete(); }, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);

        try
        {
            while (await channel.Reader.WaitToReadAsync(CancellationToken.None).ConfigureAwait(false))
            {
                while (channel.Reader.TryRead(out var item))
                    yield return EmitUpdate(run, item.Kind, item.Payload);
            }
            box.Outcome = await turnTask.ConfigureAwait(false);
        }
        finally
        {
            run.LiveText = null;
        }
    }

    /// <summary>
    /// Emits one complete reasoning block (<c>reasoning.start</c>, <c>reasoning.delta</c>,
    /// <c>reasoning.end</c>) for a turn.
    /// </summary>
    private IEnumerable<RunUpdate> EmitReasoningBlock(RunState run, string text)
    {
        run.ReasoningBlocks++;
        var id = $"{run.Id}-reasoning-{run.ReasoningBlocks}";
        yield return EmitUpdate(run, RunUpdateEventKinds.ReasoningStart, new { id });
        yield return EmitUpdate(run, RunUpdateEventKinds.ReasoningDelta, new { id, text });
        yield return EmitUpdate(run, RunUpdateEventKinds.ReasoningEnd, new { id });
    }

    /// <summary>
    /// A structured streaming run, or a <see cref="Stream"/> call whose output is an object or an
    /// array.
    /// </summary>
    private bool IsLiveStructured(RunState run) =>
        run.Structured is not null || (_capture.Value is { LiveStructured: true } && run.Output is { Kind: OutputKind.Object or OutputKind.Array });

    /// <summary>
    /// Streaming is live only when nothing has to see the whole answer first: no output guardrails
    /// and no output schema.
    /// </summary>

    private bool CanStreamLive(RunState run) =>
        (_streamingModel is not null || _streamingModelResolver is not null || run.StepOverride?.StreamFunction is not null) && (run.Output is null or { Kind: OutputKind.Text } || IsLiveStructured(run)) && (run.Guardrails ?? _guardrails) is null;

    /// <summary>
    /// The streaming model of the model the run is calling: the bound one, or the one the router
    /// picked.
    /// </summary>
    private Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, IAsyncEnumerable<ModelChunk>>? StreamingModelFor(RunState run, Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, Task<ModelTurn>> model)
    {
        if (run.StepOverride?.Provider is not null) return ReferenceEquals(model, run.StepOverride.CompleteFunction) ? run.StepOverride.StreamFunction : null;
        if (run.Route is null || _streamingModelResolver is null) return ReferenceEquals(model, _model) ? _streamingModel : null;
        try
        {
            return _streamingModelResolver(run.Route.ProviderId);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Records how long a streamed call took to send its first text or reasoning piece
    /// (<c>sf.ai.time_to_first_token_ms</c>).
    /// </summary>
    private void MarkFirstPiece(RunState run)
    {
        if (run.CallStartTimestamp is not { } start || run.FirstTokenMs is not null) return;
        run.FirstTokenMs = (long)Math.Max(0, Math.Round(_timeProvider.GetElapsedTime(start).TotalMilliseconds));
    }
}
