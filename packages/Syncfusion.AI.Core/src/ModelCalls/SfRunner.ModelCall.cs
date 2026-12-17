using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The model call members of <see cref="SfRunner"/>.
/// </summary>
/// <seealso cref="RunOptions"/>
public sealed partial class SfRunner
{
    /// <summary>
    /// Calls the model. A streaming model is used when <see cref="CanStreamLive"/> and the run
    /// still uses the bound model;
    /// each text chunk is sent to the live channel as a <c>text.delta</c> (payload <c>{ text }</c>)
    /// while the model is answering.
    /// </summary>
    private async Task<ModelTurn> CallModelAsync(
        RunState run,
        Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, Task<ModelTurn>> model,
        IReadOnlyList<RunMessage> messages,
        IReadOnlyList<ToolDeclaration> declarations,
        CancellationToken cancellationToken)
    {
        if (_telemetry is null) return await CallModelCoreAsync(run, model, messages, declarations, cancellationToken).ConfigureAwait(false);
        var attempt = _telemetry.StartChat(run.Id, ProviderOf(run), ModelIdOf(run), run.AttemptInfo?.Attempt ?? 1, messages, run.RecordInputs, run.RecordOutputs);
        try
        {
            var turn = await CallModelCoreAsync(run, model, messages, declarations, cancellationToken).ConfigureAwait(false);
            attempt.Finish(turn.Text, turn.TokenCounts, turn.FailureReason is { } failed ? failed.ToString() : null);
            return turn;
        }
        catch (Exception error)
        {
            attempt.Finish(null, null, RunTelemetry.ErrorType(error));
            throw;
        }
    }

    private async Task<ModelTurn> CallModelCoreAsync(
        RunState run,
        Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, Task<ModelTurn>> model,
        IReadOnlyList<RunMessage> messages,
        IReadOnlyList<ToolDeclaration> declarations,
        CancellationToken cancellationToken)
    {
        run.Streamed = false;
        run.ReasoningStreamedLive = false;
        run.StreamedText = "";
        run.FirstTokenMs = null;
        run.CallStartTimestamp = null;
        var streaming = CanStreamLive(run) ? StreamingModelFor(run, model) : null;
        if (streaming is null)
            return await model(messages, declarations, cancellationToken).ConfigureAwait(false);
        run.CallStartTimestamp = _timeProvider.GetTimestamp();

        ModelTurn? assembled = null;
        var joined = new System.Text.StringBuilder();
        await foreach (var chunk in streaming(messages, declarations, cancellationToken).WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            StreamActivity.Report();
            if (!string.IsNullOrEmpty(chunk.Text))
            {
                MarkFirstPiece(run);
                joined.Append(chunk.Text);
                run.StreamedText += chunk.Text;
                run.Streamed = true;
                run.LiveText?.Invoke(chunk.Text);
            }
            if (chunk.Turn is not null)
                assembled = chunk.Turn;
        }
        return assembled ?? new ModelTurn(Text: joined.Length > 0 ? joined.ToString() : null);
    }

    private async Task<(ModelTurn Turn, bool Cancelled, RunFailureKind? FailedReason)> ExecuteModelTurnWithFailoverAsync(
        RunState run,
        CancellationToken cancellationToken)
    {
        run.ModelError = null;
        var declarations = await DeclarationsAsync(run, cancellationToken).ConfigureAwait(false);
        // R9.3: a dynamic description is written before each model call that offers the tool.
        if (declarations.Any(declaration => declaration.DescriptionFactory is not null))
        {
            var described = new List<ToolDeclaration>(declarations.Count);
            foreach (var declaration in declarations)
            {
                if (declaration.DescriptionFactory is not { } factory)
                {
                    described.Add(declaration);
                    continue;
                }
                try
                {
                    described.Add(declaration with { Description = await factory(new DescriptionContext(run.Spans.Count(IsStepSpan), run.RuntimeContext)).ConfigureAwait(false) });
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    FailHook(run, "description", ex, declaration.Name);
                    return (new ModelTurn(), false, RunFailureKind.ModelError);
                }
            }
            declarations = described;
        }
        var tenant = _identity?.TenantId ?? "default";
        var chosen = run.StepOverride;
        var modelMessages = chosen?.Messages ?? EffectiveModelMessages(run);
        var instructions = chosen?.Instructions ?? ResolveInstructions(run);

        if (_router is null || run.Route is null || chosen?.Provider is not null)
        {
            var boundModel = chosen?.CompleteFunction ?? run.ActiveModel ?? _model;
            var result = await CallModelWithRetryAsync(run, boundModel, modelMessages, declarations, instructions, tenant, cancellationToken).ConfigureAwait(false);
            if (result is ModelCallStopped directStopped)
            {
                ReleaseActiveReservation(run);
                return (new ModelTurn(), false, directStopped.Reason);
            }
            if (result is ModelCallOk directOk)
            {
                SettleActiveReservation(run, directOk.Turn.TokenCounts);
                return (directOk.Turn, false, null);
            }
            var directFailed = (ModelCallFailed)result;
            ReleaseActiveReservation(run);
            if (directFailed.Error is null && directFailed.Turn.FailureReason is { } directFail)
                return (directFailed.Turn, false, directFail);
            var ex = directFailed.Error;
            if (directFailed.Classification.IsCancelled)
                return (new ModelTurn(), true, null);
            if (ex is TimeoutException || ex is OperationCanceledException)
                return (new ModelTurn(), false, RunFailureKind.Timeout);
            return (new ModelTurn(), false, RunFailureKind.ModelError);
        }

        _router.ResetHopEvents();
        var attemptedProviders = new HashSet<string>(StringComparer.Ordinal);
        var cumulativeHops = run.PendingRouterFallbackHops;
        var liveHopEvents = new List<(string ProviderId, string ErrorClass, int? RetryAfterSeconds, int? StatusCode)>();

        while (true)
        {
            var currentProvider = run.Route!;
            var currentModel = run.ActiveModel ?? _model;
            run.ModelError = null;

            var callResult = await CallModelWithRetryAsync(run, currentModel, modelMessages, declarations, instructions, tenant, cancellationToken).ConfigureAwait(false);
            if (callResult is ModelCallStopped stopped)
            {
                ReleaseActiveReservation(run);
                return (new ModelTurn(), false, stopped.Reason);
            }

            if (callResult is ModelCallOk callOk)
            {
                _router.RecordProviderOutcome(currentProvider.ProviderId, RouteOutcome.Succeeded, tenantId: tenant);
                EmitPendingRouterSpanIfAny(run, RunSpanState.Ok, currentProvider.ProviderId, currentProvider.ModelId, cumulativeHops, liveHopEvents);
                SettleActiveReservation(run, callOk.Turn.TokenCounts);
                return (callOk.Turn, false, null);
            }

            var callFailed = (ModelCallFailed)callResult;
            var turn = callFailed.Turn;
            var caughtException = callFailed.Error;
            var classification = callFailed.Classification;
            var firstByteSent = callFailed.FirstByteSent;
            var outcomeRecorded = callFailed.Recorded;

            // Release the current hop's reservation immediately on any failure or cancellation
            ReleaseActiveReservation(run);

            if (classification.IsCancelled)
            {
                EmitPendingRouterSpanIfAny(run, RunSpanState.Ok, currentProvider.ProviderId, currentProvider.ModelId, cumulativeHops, liveHopEvents);
                return (new ModelTurn(), true, null);
            }

            // Once streaming has started (firstByteSent is true), do not failover: keep the partial
            // streamed text.
            if (firstByteSent || !classification.IsRetryable || !RouteResponseValidator.CanFailoverStream(firstByteSent ? RouteStreamProgress.AfterFirstByte : RouteStreamProgress.BeforeFirstByte))
            {
                if (!outcomeRecorded) _router.RecordProviderOutcome(
                    currentProvider.ProviderId,
                    RouteOutcome.FailedWithoutBreakerTrip,
                    new RouteFailure(classification.ErrorClass, classification.StatusCode, classification.RetryAfterSeconds),
                    tenantId: tenant);
                EmitPendingRouterSpanIfAny(run, RunSpanState.Ok, currentProvider.ProviderId, currentProvider.ModelId, cumulativeHops, liveHopEvents);
                if (caughtException is not null)
                {
                    if (caughtException is TimeoutException || (caughtException is OperationCanceledException && !cancellationToken.IsCancellationRequested))
                    {
                        return (new ModelTurn(), false, RunFailureKind.Timeout);
                    }
                    return (turn, false, RunFailureKind.ModelError);
                }
                return (turn, false, classification.TerminalFailureReason);
            }

            // Retryable pre-first-chunk failure: record on circuit breaker +
            // RoutePriorityAffinityEngine, add hop event, and try next provider
            var effectiveMaxRetryAfter = (_router as RouteInProcessEngine)?.MaxRetryAfter ?? RouteInProcessEngine.DefaultMaxRetryAfter;
            int? cappedRetryAfter = classification.RetryAfterSeconds is > 0
                ? Math.Min(Math.Max(1, classification.RetryAfterSeconds.Value), effectiveMaxRetryAfter)
                : null;
            if (!outcomeRecorded)
                _router.RecordProviderOutcome(
                    currentProvider.ProviderId,
                    RouteOutcome.Failed,
                    new RouteFailure(classification.ErrorClass, classification.StatusCode, cappedRetryAfter),
                    tenantId: tenant);

            liveHopEvents.Add((currentProvider.ProviderId, classification.ErrorClass, cappedRetryAfter, classification.StatusCode));
            attemptedProviders.Add(currentProvider.ProviderId);
            cumulativeHops++;

            // If no modelResolver is configured, there is only the single bound _model callback, so
            // no distinct fallback model can be resolved
            if (_modelResolver is null)
            {
                EmitPendingRouterSpanIfAny(run, RunSpanState.Ok, currentProvider.ProviderId, currentProvider.ModelId, cumulativeHops - 1, []);
                return (new ModelTurn(), false, classification.TerminalFailureReason);
            }

            var nextDecision = _router.Route(new RouteRequest(
                tenant,
                _routing.TaskKind,
                _routing.PolicyTier,
                run.ContextReport?.TotalTokensUsed ?? 0,
                run.RequiresLocalModel,
                run.ForceRouteToLocalModel,
                IsOffline: _routing.IsOffline,
                ExcludedProviders: attemptedProviders,
                InitialFallbackHops: cumulativeHops));

            Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, Task<ModelTurn>>? nextModel = null;
            var nextUnresolvable = false;
            if (nextDecision.IsAllowed && nextDecision.Provider is not null)
            {
                try
                {
                    nextModel = _modelResolver(nextDecision.Provider.ProviderId);
                    if (nextModel is null)
                        nextUnresolvable = true;
                    else if (nextDecision.IsLocalOnly && !IsLocalProvider(nextDecision.Provider.ProviderId))
                        nextUnresolvable = true;
                }
                catch
                {
                    nextUnresolvable = true;
                }
            }

            if (!nextDecision.IsAllowed || nextDecision.Provider is null || nextUnresolvable)
            {
                _router.ReleaseReservation(nextDecision.ReservationId);
                var terminalReason = nextDecision.Failure == RouteFailureKind.QuotaExceeded
                    ? RunFailureKind.QuotaExceeded
                    : classification.TerminalFailureReason;
                EmitPendingRouterSpanIfAny(run, RunSpanState.Error, "none", "none", nextDecision.FallbackHops, liveHopEvents, forceEmit: true);
                return (new ModelTurn(), false, terminalReason);
            }

            cumulativeHops = nextDecision.FallbackHops;
            run.PendingRouterFallbackHops = cumulativeHops;
            run.LocalOnly = nextDecision.IsLocalOnly;
            run.ActiveReservationId = nextDecision.ReservationId;
            run.Route = nextDecision.Provider;
            run.ActiveModel = nextModel;
        }
    }

    /// <summary>
    /// The finish-reason fields of a model span, copied from the turn. A turn without a finish
    /// reason gives none (RG-08 D3a).
    /// </summary>
    private static (FinishReason? Finish, string? Raw) FinishSpanFields(ModelTurn turn) =>
        (turn.FinishReason, turn.RawFinishReason);

    /// <summary>
    /// One model span for one model call: its own counts and finish reason, and the purpose when
    /// the call is not a step (RG-04 D1, D2).
    /// </summary>
    private RunSpan ModelSpan(RunState run, RunSpanState state, ModelTurn turn, ModelTokenCounts? counts, Dictionary<string, string>? spanAttrs, string? purpose = null)
    {
        var attributes = WithAttempt(run, spanAttrs);
        if (purpose is not null)
        {
            var merged = attributes is null ? new Dictionary<string, string>(StringComparer.Ordinal) : new Dictionary<string, string>(attributes, StringComparer.Ordinal);
            merged["sf.ai.purpose"] = purpose;
            attributes = merged;
        }
        var (finish, raw) = FinishSpanFields(turn);
        return new RunSpan(RunSpanKind.Model, run.Spans.Count, state, TokenCounts: counts,
            Provider: ProviderOf(run), ModelId: ModelIdOf(run),
            Attributes: attributes, FinishReason: finish, RawFinishReason: raw);
    }

    private static IReadOnlyDictionary<string, string>? WithAttempt(RunState run, Dictionary<string, string>? spanAttrs)
    {
        var settings = run.CallSettings;
        var hasSettings = settings?.Temperature is not null || settings?.MaxOutputTokens is not null
            || settings?.ToolChoice is { Kind: not ToolChoiceKind.Auto } || run.Warning is not null || settings?.Reasoning?.Effort is not null;
        if (run.AttemptInfo is null && run.FirstTokenMs is null && !hasSettings) return spanAttrs;
        var merged = spanAttrs is null ? new Dictionary<string, string>(StringComparer.Ordinal) : new Dictionary<string, string>(spanAttrs, StringComparer.Ordinal);
        // RG-02: only values the caller set (per run or as a runner default) are recorded.
        if (settings?.Temperature is { } temperature) merged["gen_ai.request.temperature"] = temperature.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
        if (settings?.MaxOutputTokens is { } maxTokens) merged["gen_ai.request.max_tokens"] = maxTokens.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (settings?.ToolChoice is { Kind: not ToolChoiceKind.Auto } choice)
            merged["sf.ai.tool_choice"] = choice.Kind switch { ToolChoiceKind.None => "none", ToolChoiceKind.Required => "required", _ => $"tool:{choice.ToolName}" };
        if (run.Warning is not null) merged["sf.ai.warning"] = run.Warning;
        if (settings?.Reasoning?.Effort is { } reasoningEffort) merged["gen_ai.request.reasoning_effort"] = reasoningEffort.ToString().ToLowerInvariant();
        run.AddAttemptAttributes(merged);
        if (run.FirstTokenMs is { } firstToken)
            merged["sf.ai.time_to_first_token_ms"] = firstToken.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return merged;
    }

    private abstract record ModelCallResult;

    private sealed record ModelCallOk(ModelTurn Turn) : ModelCallResult;

    private sealed record ModelCallStopped(RunFailureKind Reason) : ModelCallResult;

    private sealed record ModelCallFailed(
        ModelTurn Turn,
        Exception? Error,
        LiveModelFailureClassification Classification,
        bool FirstByteSent,
        bool Recorded) : ModelCallResult;

    /// <summary>
    /// The wait before retry number <paramref name="retryIndex"/> (0 for the first retry): the
    /// provider's Retry-After, or exponential backoff with jitter, capped by <c>MaxDelayMs</c>.
    /// </summary>
    private int BackoffMs(int retryIndex, int? retryAfterSeconds)
    {
        if (retryAfterSeconds is > 0)
            return (int)Math.Min(_retry.MaxDelay, retryAfterSeconds.Value * 1000L);
        var ceiling = (int)Math.Min(_retry.MaxDelay, _retry.InitialDelay * Math.Pow(2, retryIndex));
        return string.Equals(_retry.Jitter, "none", StringComparison.Ordinal) ? ceiling : (int)Math.Floor(Jitter() * ceiling);
    }

    /// <summary>
    /// Tokens already used by the run plus an estimate of the request about to be sent (design D4).
    /// </summary>
    private bool WouldExceedTokenBudget(RunState run, IReadOnlyList<RunMessage> messages, string? instructions)
    {
        if (_maxRunTokens is not { } limit) return false;
        var estimate = RouteCostEstimator.EstimateTokens(instructions ?? "");
        foreach (var message in messages)
            estimate += RouteCostEstimator.EstimateTokens(message.Text ?? "");
        return run.TokensUsed + estimate > limit;
    }

    /// <summary>
    /// Whether the router keeps this provider out (breaker open, or a half-open probe just failed).
    /// </summary>
    private bool BreakerBlocks(string providerId, string tenant)
    {
        var breaker = (_router as RouteInProcessEngine)?.CircuitBreaker;
        if (breaker is null) return false;
        return breaker.GetState(providerId) != RouteCircuitState.Closed
            || breaker.GetState($"{tenant}:{providerId}") != RouteCircuitState.Closed;
    }

    /// <summary>
    /// Waits for a backoff on the runner's <see cref="TimeProvider"/>, and ends early when the
    /// token is cancelled.
    /// </summary>
    private async Task SleepAsync(int delayMs, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(TimeSpan.FromMilliseconds(delayMs), _timeProvider, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }

    /// <summary>
    /// One model call with a timeout. The model's own token is cancelled when the timeout fires.
    /// </summary>
    private async Task<ModelTurn> CallModelWithTimeoutAsync(
        RunState run,
        Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, Task<ModelTurn>> model,
        IReadOnlyList<RunMessage> messages,
        IReadOnlyList<ToolDeclaration> declarations,
        CancellationToken cancellationToken)
    {
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        // Disposing the timer does not wait for a callback already running, so the call can end and
        // dispose the source first.
        using var timer = _timeProvider.CreateTimer(static state => CancelIfNotDisposed((CancellationTokenSource)state!), timeoutSource, TimeSpan.FromMilliseconds(_modelCallTimeoutMs), System.Threading.Timeout.InfiniteTimeSpan);
        // A model that streams reports every piece it reads, so the timeout then bounds the wait
        // for the first piece and the gap
        // between pieces, not the whole answer (runTimeoutMs still caps the run).
        // timeout.ChunkMs bounds the gap between pieces once the first one arrived; a stall then
        // fails without a retry.
        var chunkMs = run.Timeout?.ChunkMs;
        var chunkFlag = new System.Runtime.CompilerServices.StrongBox<bool>();
        ITimer? chunkTimer = null;
        try
        {
            using (StreamActivity.Enter(() =>
            {
                timer.Change(TimeSpan.FromMilliseconds(_modelCallTimeoutMs), System.Threading.Timeout.InfiniteTimeSpan);
                if (chunkMs is not { } gap) return;
                if (chunkTimer is null)
                {
                    chunkTimer = _timeProvider.CreateTimer(static state =>
                    {
                        var (flag, source) = ((System.Runtime.CompilerServices.StrongBox<bool>, CancellationTokenSource))state!;
                        flag.Value = true;
                        CancelIfNotDisposed(source);
                    }, (chunkFlag, timeoutSource), TimeSpan.FromMilliseconds(gap), System.Threading.Timeout.InfiniteTimeSpan);
                }
                else
                {
                    chunkTimer.Change(TimeSpan.FromMilliseconds(gap), System.Threading.Timeout.InfiniteTimeSpan);
                }
            }))
            {
                try
                {
                    return await CallModelAsync(run, model, messages, declarations, timeoutSource.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested && timeoutSource.IsCancellationRequested)
                {
                    if (chunkFlag.Value)
                    {
                        var stalled = new AIException($"The model stream went quiet for {chunkMs} ms.", AIErrorCodes.ProviderStreamTimeout, details: new AIExceptionOptions { StatusCode = 0 });
                        stalled.Data["ChunksEmitted"] = 1;
                        throw stalled;
                    }
                    throw new TimeoutException($"Model call timed out after {_modelCallTimeoutMs} ms.");
                }
            }
        }
        finally
        {
            chunkTimer?.Dispose();
        }
    }

    internal static void CancelIfNotDisposed(CancellationTokenSource source)
    {
        try
        {
            source.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // The model call already finished and released the source.
        }
    }

    /// <summary>
    /// Calls the model, retrying a rate-limit, server or timeout error with backoff (design D2,
    /// D3). Used by the direct path and by
    /// each router hop. Never retries after text was streamed, never for other errors, and stops
    /// when the router's breaker for the
    /// provider is not closed. Every failed attempt that is retried counts toward the breaker.
    /// </summary>
    private async Task<ModelCallResult> CallModelWithRetryAsync(
        RunState run,
        Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, Task<ModelTurn>> model,
        IReadOnlyList<RunMessage> messages,
        IReadOnlyList<ToolDeclaration> declarations,
        string? instructions,
        string tenant,
        CancellationToken cancellationToken)
    {
        run.AttemptInfo = null;
        run.FirstModelCallTimestamp ??= _timeProvider.GetTimestamp();
        var delayMs = 0;
        for (var attempt = 1; ; attempt++)
        {
            if (run.Timeout?.TotalMs is { } runTimeout
                && _timeProvider.GetElapsedTime(run.FirstModelCallTimestamp.Value).TotalMilliseconds >= runTimeout)
            {
                run.RunError = new RunError(AIErrorCodes.RunnerTimeout, $"The run took longer than its {runTimeout} ms time limit.");
                return new ModelCallStopped(RunFailureKind.Timeout);
            }

            if (WouldExceedTokenBudget(run, messages, instructions))
            {
                // Recorded like runner.input_too_long: a guardrail span carries the code, and no
                // model span is written for the call that was not made.
                run.RecordSpan(new RunSpan(RunSpanKind.Guardrail, run.Spans.Count, RunSpanState.Error, Attributes: new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["sf.ai.error.code"] = AIErrorCodes.RunnerTokenBudgetExceeded,
                    ["sf.ai.error.message"] = $"The run has used {run.TokensUsed} tokens and the next model call would go over the limit of {_maxRunTokens}.",
                }));
                run.BudgetStopped = true;
                run.RunError = new RunError(AIErrorCodes.RunnerTokenBudgetExceeded, $"The run would go over the token limit of {_maxRunTokens}.");
                return new ModelCallStopped(RunFailureKind.QuotaExceeded);
            }

            if (attempt > 1) run.AttemptInfo = (attempt, delayMs);

            ModelTurn turn = new();
            Exception? caught = null;
            try
            {
                using (ModelCallScopes.EnterOutputSchema(ToolInputSchema.NormalizeOutputSchema(run.OutputSchemaJson)))
                using (ModelCallScopes.EnterOutputInfo(new OutputInfoOptions { IsJson = run.IsJsonOutput, Name = run.Output?.Name, Description = run.Output?.Description, IsStrict = run.Output?.IsStrict == true }))
                using (ModelCallScopes.EnterInstructions(instructions))
                using (ModelCallScopes.EnterWarningSink(code => run.Warning = SpanWarnings.Append(run.Warning, code)))
                using (ModelCallScopes.EnterCallSettings(run.IsRepairCall && SettingsForCall(run) is { } repair ? repair with { Temperature = null } : SettingsForCall(run)))
                {
                    turn = await CallModelWithTimeoutAsync(run, model, messages, declarations, cancellationToken).ConfigureAwait(false);
                }
            }
            catch (Exception ex)
            {
                caught = ex;
                run.ModelError = ex as AIException;
            }

            if (caught is null && turn.FailureReason is null)
            {
                if (turn.TokenCounts is { } counts) run.TokensUsed += counts.Input + counts.Output;
                run.ProviderMetadata = turn.ProviderMetadata;
                _capture.Value?.Record(turn.ProviderMetadata, turn.Response, run.IsRepairCall);
                run.ToolChoiceUsed = true;
                if (turn.Warnings is { Count: > 0 } turnWarnings)
                    foreach (var code in turnWarnings) run.Warning = SpanWarnings.Append(run.Warning, code);
                // RG-10 D6: with summary none the reasoning text is ignored, whatever the provider
                // returned.
                if (run.CallSettings?.Reasoning?.Summary == ReasoningSummary.None && turn.Reasoning is not null)
                    turn = turn with { Reasoning = null };
                // RG-09 D5: Core enforces none; the handler of a tool call the model made anyway
                // never runs.
                if (run.CallSettings?.ToolChoice is { Kind: ToolChoiceKind.None } && turn.ToolCalls is { Count: > 0 })
                {
                    turn = turn with { ToolCalls = null };
                    run.Warning = SpanWarnings.Append(run.Warning, "tool_choice_ignored");
                }
                run.RunError = null;
                return new ModelCallOk(turn);
            }

            // Reasoning streamed this call counts too: Streamed is reset at the start of every
            // call, so this is this call's output.
            var firstByteSent = run.Streamed || run.ReasoningStreamedLive || (caught is not null && HasFirstByteBeenSent(caught));
            LiveModelFailureClassification classification;
            if (caught is not null)
            {
                classification = ClassifyLiveModelException(caught, cancellationToken, _timeProvider.GetUtcNow());
            }
            else
            {
                var isTurnTimeout = turn.FailureReason == RunFailureKind.Timeout;
                classification = new LiveModelFailureClassification(
                    IsCancelled: false,
                    IsRetryable: isTurnTimeout,
                    ShouldTripCircuitBreaker: isTurnTimeout,
                    ErrorClass: isTurnTimeout ? "Timeout" : turn.FailureReason!.Value.ToString(),
                    StatusCode: isTurnTimeout ? 504 : null,
                    RetryAfterSeconds: null,
                    TerminalFailureReason: turn.FailureReason!.Value);
            }

            var failed = new ModelCallFailed(turn, caught, classification, firstByteSent, Recorded: false);
            if (classification.IsCancelled || firstByteSent || !classification.IsRetryable || attempt >= (run.CallSettings?.MaxRetries is { } maxRetries ? maxRetries + 1 : _retry.MaxAttempts))
            {
                run.RunError = ModelRunError(caught, classification);
                return failed;
            }

            // This attempt will be retried unless the breaker says to stop: it counts toward the
            // breaker now.
            var provider = run.Route?.ProviderId;
            if (_router is not null && provider is not null)
            {
                _router.RecordProviderOutcome(
                    provider,
                    classification.ShouldTripCircuitBreaker ? RouteOutcome.Failed : RouteOutcome.FailedWithoutBreakerTrip,
                    new RouteFailure(classification.ErrorClass, classification.StatusCode, classification.RetryAfterSeconds),
                    tenantId: tenant);
                if (BreakerBlocks(provider, tenant))
                    return failed with { Recorded = true };
            }

            AddAttemptErrorSpan(run, attempt, delayMs);
            run.ModelError = null;
            delayMs = BackoffMs(attempt - 1, classification.RetryAfterSeconds);
            await SleepAsync(delayMs, cancellationToken).ConfigureAwait(false);
            if (cancellationToken.IsCancellationRequested)
            {
                var cancelClassification = ClassifyLiveModelException(new OperationCanceledException(cancellationToken), cancellationToken, _timeProvider.GetUtcNow());
                run.RunError = ModelRunError(caught, cancelClassification);
                return new ModelCallFailed(new ModelTurn(), caught, cancelClassification, false, Recorded: true);
            }
        }
    }

    private void AddAttemptErrorSpan(RunState run, int attempt, int delayMs)
    {
        var attributes = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["sf.ai.attempt"] = attempt.ToString(System.Globalization.CultureInfo.InvariantCulture),
        };
        if (delayMs > 0)
            attributes["sf.ai.retry_delay_ms"] = delayMs.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (run.ModelError is { } coded)
        {
            attributes["sf.ai.error.code"] = coded.Code;
            attributes["sf.ai.error.message"] = ModelErrorText.SpanErrorMessage(coded);
        }
        run.RecordSpan(new RunSpan(RunSpanKind.Model, run.Spans.Count, RunSpanState.Error,
            Provider: ProviderOf(run), ModelId: ModelIdOf(run), Attributes: attributes, FinishReason: FinishReason.Error));
    }

    private static void EmitPendingRouterSpanIfAny(
        RunState run,
        RunSpanState state,
        string provider,
        string modelId,
        int fallbackHops,
        IReadOnlyList<(string ProviderId, string ErrorClass, int? RetryAfterSeconds, int? StatusCode)> liveHopEvents,
        bool forceEmit = false)
    {
        if (run.PendingRouterSpanAttributes is null && !forceEmit)
            return;

        var nextAttrs = run.PendingRouterSpanAttributes is not null
            ? new Dictionary<string, string>(run.PendingRouterSpanAttributes, StringComparer.Ordinal)
            : new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["sf.ai.router.policy_tier"] = "balanced",
            };
        run.PendingRouterSpanAttributes = null;
        nextAttrs["sf.ai.router.fallback_hops"] = fallbackHops.ToString(System.Globalization.CultureInfo.InvariantCulture);
        for (var i = 0; i < liveHopEvents.Count; i++)
        {
            var ev = liveHopEvents[i];
            nextAttrs[$"sf.ai.router.hop.{i}.provider"] = ev.ProviderId;
            nextAttrs[$"sf.ai.router.hop.{i}.error"] = ev.ErrorClass;
            if (ev.RetryAfterSeconds is { } ra)
                nextAttrs[$"sf.ai.router.hop.{i}.retry_after_s"] = ra.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        run.RecordRouterSpan(new RunSpan(
            RunSpanKind.Router,
            run.Spans.Count,
            state,
            Provider: provider,
            ModelId: modelId,
            DurationMs: 0,
            Attributes: nextAttrs));
    }

    private void SettleActiveReservation(RunState run, ModelTokenCounts? tokenCounts)
    {
        var reservationId = run.ActiveReservationId;
        if (string.IsNullOrWhiteSpace(reservationId))
            return;
        run.ActiveReservationId = null;
        int? actualTokens = tokenCounts is not null ? tokenCounts.Input + tokenCounts.Output : null;
        _router?.SettleReservation(reservationId, actualTokens);
    }

    private void ReleaseActiveReservation(RunState run)
    {
        var reservationId = run.ActiveReservationId;
        if (string.IsNullOrWhiteSpace(reservationId))
            return;
        run.ActiveReservationId = null;
        _router?.ReleaseReservation(reservationId);
    }
}
