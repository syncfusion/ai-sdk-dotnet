using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The tool invoke members of <see cref="SfRunner"/>.
/// </summary>
/// <seealso cref="RunOptions"/>
public sealed partial class SfRunner
{
    /// <summary>
    /// This tool's entry of the run's tools context, or <c>null</c> when the run gave it none.
    /// </summary>
    private static JsonElement? ToolContextOf(RunState run, string toolName) =>
        run.ToolsContext is { } map && map.TryGetValue(toolName, out var value) ? value : null;

    /// <summary>
    /// The low-confidence document a non-read-only tool call refers to, or <c>null</c>.
    /// </summary>
    private static (string DocumentId, double Confidence)? LowConfidenceGate(RunState run, ToolDeclaration declaration, JsonElement? input)
    {
        if (declaration.Kind == ToolKind.KnowledgeRetrieval || declaration.IsReadOnlyHint == true) return null;
        if (input is not { ValueKind: JsonValueKind.Object } obj
            || !obj.TryGetProperty("documentId", out var id) || id.ValueKind != JsonValueKind.String) return null;
        var documentId = id.GetString()!;
        return run.LowConfidenceDocuments.TryGetValue(documentId, out var confidence) ? (documentId, confidence) : null;
    }

    /// <summary>
    /// Tracks or clears a low-confidence document from a tool result; only the result's own flags
    /// decide.
    /// </summary>
    private static void TrackLowConfidence(RunState run, string text, string inputJson)
    {
        if (string.IsNullOrEmpty(text) || text[0] != '{') return;
        try
        {
            using var doc = JsonDocument.Parse(text);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return;
            string? documentId = root.TryGetProperty("documentId", out var idEl) && idEl.ValueKind == JsonValueKind.String ? idEl.GetString() : null;
            if (documentId is null)
            {
                using var inputDoc = JsonDocument.Parse(inputJson);
                if (inputDoc.RootElement.ValueKind == JsonValueKind.Object
                    && inputDoc.RootElement.TryGetProperty("documentId", out var inId) && inId.ValueKind == JsonValueKind.String)
                    documentId = inId.GetString();
            }
            if (documentId is null) return;
            var flagged = root.TryGetProperty("requiresHumanVerification", out var rhv) ? rhv.ValueKind : JsonValueKind.Undefined;
            var reviewRequired = root.TryGetProperty("status", out var st) && st.ValueKind == JsonValueKind.String && st.GetString() == "ReviewRequired";
            if (flagged == JsonValueKind.True || reviewRequired)
            {
                double? lowest = null;
                if (root.TryGetProperty("provenance", out var prov) && prov.ValueKind == JsonValueKind.Object)
                {
                    foreach (var field in prov.EnumerateObject())
                    {
                        if (field.Value.ValueKind == JsonValueKind.Object
                            && field.Value.TryGetProperty("confidence", out var c) && c.ValueKind == JsonValueKind.Number)
                            lowest = lowest is null ? c.GetDouble() : Math.Min(lowest.Value, c.GetDouble());
                    }
                }
                if (lowest is not null) run.LowConfidenceDocuments[documentId] = lowest.Value;
            }
            else if (flagged == JsonValueKind.False)
            {
                run.LowConfidenceDocuments.Remove(documentId);
            }
        }
        catch (JsonException)
        {
        }
    }

    /// <summary>
    /// What a handler gave back, or the error it threw, with the context it ran in and how long it
    /// took.
    /// </summary>
    private sealed record ToolHandlerOutcome(string? Result, Exception? Error, ToolExecutionContext Context, long ElapsedMs);

    /// <summary>
    /// Finds the registered, active tool a call names, and the validation text when its input is
    /// not valid.
    /// </summary>
    private ((ToolDeclaration Declaration, Func<string, CancellationToken, Task<string>> Handler)? Tool, string? InvalidText) CheckToolCall(RunState run, ToolCall call)
    {
        if (!run.Visible.Contains(call.Name) || !run.Tools.TryGetValue(call.Name, out var tool)) return (null, null);
        return (tool, InvalidInputText(tool.Declaration, call.InputJson));
    }

    /// <summary>
    /// Adds the warning <c>tool_repair_failed</c> to the span of a call whose <c>RepairToolCall</c>
    /// threw.
    /// </summary>
    private static void WarnRepairFailed(RunState run, ToolCallPlan plan)
    {
        if (!plan.IsRepairFailed || run.Spans.Count == 0) return;
        var last = run.Spans[^1];
        var attributes = last.Attributes is null ? new Dictionary<string, string>(StringComparer.Ordinal) : new Dictionary<string, string>(last.Attributes, StringComparer.Ordinal);
        attributes["sf.ai.warning"] = SpanWarnings.Append(attributes.GetValueOrDefault("sf.ai.warning"), "tool_repair_failed");
        run.Spans[^1] = last with { Attributes = attributes };
    }

    private static bool HasStaleBaseState(ToolDeclaration declaration) =>
        !string.IsNullOrEmpty(declaration.ExpectedBaseStateHash) && !string.IsNullOrEmpty(declaration.CurrentStateHash)
        && !string.Equals(declaration.ExpectedBaseStateHash, declaration.CurrentStateHash, StringComparison.Ordinal);

    /// <summary>
    /// Starts a handler once a slot is free; slots go to the calls in the order they asked.
    /// </summary>
    private async Task<ToolHandlerOutcome> InvokeHandlerLimitedAsync(
        RunState run,
        (ToolDeclaration Declaration, Func<string, CancellationToken, Task<string>> Handler) tool,
        string toolCallId,
        string inputJson,
        SemaphoreSlim slots,
        CancellationToken cancellationToken)
    {
        try
        {
            await slots.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            return new ToolHandlerOutcome(null, ex, new ToolExecutionContext(toolCallId, tool.Declaration.Name, run.Id, run.ThreadId, []), 0);
        }
        try
        {
            return await InvokeHandlerAsync(run, tool, toolCallId, inputJson, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            try { slots.Release(); } catch (ObjectDisposedException) { }
        }
    }

    /// <summary>
    /// Runs the handler of a tool, with the run, identity and tool scopes, and its time limit.
    /// Never throws: the error is in the outcome.
    /// </summary>
    private async Task<ToolHandlerOutcome> InvokeHandlerAsync(
        RunState run,
        (ToolDeclaration Declaration, Func<string, CancellationToken, Task<string>> Handler) tool,
        string toolCallId,
        string inputJson,
        CancellationToken cancellationToken)
    {
        var executionContext = new ToolExecutionContext(toolCallId, tool.Declaration.Name, run.Id, run.ThreadId, HistorySnapshot(run), ToolContextOf(run, tool.Declaration.Name));
        var watch = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            string? rawResult;
            using (RunScope.Enter(run.Id))
            using (TenantIdentityScope.Enter(_identity))
            using (ToolExecutionContext.Enter(executionContext))
            {
                var toolMs = run.Timeout?.ForTool(tool.Declaration.Name);
                if (toolMs is not null || RemainingMs(run) is not null || cancellationToken.CanBeCanceled)
                {
                    using var toolSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                    var handlerTask = tool.Handler(inputJson, toolSource.Token);
                    rawResult = await BoundAsync(run, handlerTask, toolMs, $"Tool '{tool.Declaration.Name}'", cancellationToken, toolSource).ConfigureAwait(false);
                }
                else
                {
                    rawResult = await tool.Handler(inputJson, cancellationToken).ConfigureAwait(false);
                }
            }
            return new ToolHandlerOutcome(rawResult, null, executionContext, watch.ElapsedMilliseconds);
        }
        catch (Exception error)
        {
            return new ToolHandlerOutcome(null, error, executionContext, watch.ElapsedMilliseconds);
        }
    }

    /// <summary>
    /// Milliseconds left before the run's <c>TotalMs</c> deadline, or <c>null</c> when it has none.
    /// </summary>
    private int? RemainingMs(RunState run)
    {
        if (run.Timeout?.TotalMs is not { } total || run.StartTimestamp is not { } start)
            return null;
        return (int)Math.Max(0, total - _timeProvider.GetElapsedTime(start).TotalMilliseconds);
    }

    /// <summary>
    /// Waits for <paramref name="task"/>, but gives up when the shorter of
    /// <paramref name="toolMs"/>
    /// and the time left to the run's deadline passes (<c>tool.timeout</c> or
    /// <c>runner.timeout</c>), or when the caller cancels. <paramref name="handlerSource"/> is
    /// cancelled on a give-up so a handler that listens to its token can stop.
    /// </summary>
    private async Task<T> BoundAsync<T>(RunState run, Task<T> task, int? toolMs, string label, CancellationToken caller, CancellationTokenSource? handlerSource)
    {
        var remaining = RemainingMs(run);
        var isDeadline = remaining is { } left && (toolMs is null || left <= toolMs);
        var limit = isDeadline ? remaining : toolMs;
        _ = task.ContinueWith(static t => _ = t.Exception, TaskContinuationOptions.OnlyOnFaulted);
        var aborted = new TaskCompletionSource();
        using var registration = caller.Register(static state => ((TaskCompletionSource)state!).TrySetResult(), aborted);
        using var stopDelay = new CancellationTokenSource();
        var delay = limit is { } ms ? Task.Delay(TimeSpan.FromMilliseconds(ms), _timeProvider, stopDelay.Token) : aborted.Task;
        var winner = await Task.WhenAny(task, delay, aborted.Task).ConfigureAwait(false);
        stopDelay.Cancel();
        if (winner == task)
            return await task.ConfigureAwait(false);
        handlerSource?.Cancel();
        caller.ThrowIfCancellationRequested();
        if (isDeadline)
        {
            var message = $"The run took longer than its {run.Timeout!.TotalMs} ms time limit.";
            run.RunError = new RunError(AIErrorCodes.RunnerTimeout, message);
            throw new AIException(message, AIErrorCodes.RunnerTimeout);
        }
        var timeoutMessage = $"{label} timed out after {toolMs} ms.";
        if (run.ToolErrorPolicy == Core.ToolErrorPolicy.Fail) run.RunError = new RunError(AIErrorCodes.ToolTimeout, timeoutMessage);
        throw new AIException(timeoutMessage, AIErrorCodes.ToolTimeout);
    }

    private static RunFailureKind ToolFailureReason(RunState run) =>
        run.RunError?.Code == AIErrorCodes.RunnerTimeout ? RunFailureKind.Timeout : RunFailureKind.ToolError;

    private async Task ExecuteAsync(
        RunState run,
        (ToolDeclaration Declaration, Func<string, CancellationToken, Task<string>> Handler) tool,
        string toolCallId,
        string inputJson,
        CancellationToken cancellationToken,
        bool fromApproval = false,
        Task<ToolHandlerOutcome>? started = null)
    {
        // Fallback for callers that did not pre-check; the callers already did, so this adds no
        // second span.
        if (!fromApproval && InvalidInputText(tool.Declaration, inputJson) is { } invalid)
        {
            run.AddToolMessage(new RunMessage(RunMessageKind.Tool, invalid, ToolCallId: toolCallId, ToolName: tool.Declaration.Name, IsFailed: true, ToolInputJson: inputJson), error: (AIErrorCodes.ToolInputInvalid, invalid));
            return;
        }
        if (_authorization is not null && _identity is not null)
        {
            var decision = await _authorization.EvaluatePolicyAsync(new ToolCall(toolCallId, tool.Declaration.Name, inputJson), _identity, cancellationToken).ConfigureAwait(false);
            if (decision == ToolAuthorizationDecisionKind.Denied)
            {
                await EmitAuditAsync(run, ComplianceAuditEventKinds.ToolAuthorizationDenied, new { toolCallId, input = inputJson }, toolName: tool.Declaration.Name, approved: false, cancellationToken: cancellationToken).ConfigureAwait(false);
                run.AddSpan(RunSpanKind.Tool, RunSpanState.Error, tool.Declaration.Name);
                run.AddToolMessage(new RunMessage(RunMessageKind.Tool, $"Tool '{tool.Declaration.Name}' is not authorized for the current identity.", ToolCallId: toolCallId, ToolName: tool.Declaration.Name, IsFailed: true, ToolInputJson: inputJson));
                if (run.DirectToolAction) run.HandlerFailed = true;
                return;
            }
            if (!fromApproval && decision == ToolAuthorizationDecisionKind.RequiresUserApproval)
            {
                run.AddSpan(RunSpanKind.Approval, RunSpanState.Ok, tool.Declaration.Name);
                QueueApproval(run, tool.Declaration, toolCallId, ParseInput(inputJson), inputJson);
                await EmitAuditAsync(run, ComplianceAuditEventKinds.ApprovalRequested, new { toolCallId, input = inputJson }, toolName: tool.Declaration.Name, cancellationToken: cancellationToken).ConfigureAwait(false);
                return;
            }
        }

        await EmitAuditAsync(run, ComplianceAuditEventKinds.ToolAuthorized, new { toolCallId, input = inputJson }, toolName: tool.Declaration.Name, approved: true, cancellationToken: cancellationToken).ConfigureAwait(false);
        if (!string.IsNullOrEmpty(tool.Declaration.ExpectedBaseStateHash)
            && !string.IsNullOrEmpty(tool.Declaration.CurrentStateHash)
            && !string.Equals(tool.Declaration.ExpectedBaseStateHash, tool.Declaration.CurrentStateHash, StringComparison.Ordinal))
        {
            run.AddSpan(RunSpanKind.Tool, RunSpanState.Error, tool.Declaration.Name);
            var conflictPayload = JsonSerializer.Serialize(new
            {
                succeeded = false,
                errorCode = "STALE_BASE_STATE_HASH",
                expectedBaseStateHash = tool.Declaration.ExpectedBaseStateHash,
                currentStateHash = tool.Declaration.CurrentStateHash,
            });
            run.AddToolMessage(new RunMessage(RunMessageKind.Tool, conflictPayload, ToolCallId: toolCallId, ToolName: tool.Declaration.Name, IsFailed: true, ToolInputJson: inputJson));
            if (run.DirectToolAction) run.HandlerFailed = true;
            return;
        }
        var toolCall = _telemetry?.StartTool(run.Id, tool.Declaration.Name, toolCallId, inputJson, run.RecordInputs, run.RecordOutputs);
        var hasCallbacks = _liveRuns.ContainsKey(run.Id);
        CallbackToolCall? callbackCall = null;
        var handlerWatch = System.Diagnostics.Stopwatch.StartNew();
        if (hasCallbacks)
        {
            callbackCall = new CallbackToolCall(toolCallId, tool.Declaration.Name, ParseInput(inputJson) ?? ParseInput("{}")!.Value);
            var startEvent = new ToolExecutionStartEvent(callbackCall, HistorySnapshot(run), ToolContextOf(run, tool.Declaration.Name));
            await InvokeCallbackAsync(run.PerRunCallbacks, c => c.OnToolExecutionStart is { } h ? t => h(startEvent, t) : null, cancellationToken, run: run).ConfigureAwait(false);
            handlerWatch.Restart();
        }
        long? startedMs = null;
        try
        {
            var outcome = await (started ?? InvokeHandlerAsync(run, tool, toolCallId, inputJson, cancellationToken)).ConfigureAwait(false);
            if (outcome.Error is not null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(outcome.Error).Throw();
            var executionContext = outcome.Context;
            var rawResult = outcome.Result;
            if (started is not null) startedMs = outcome.ElapsedMs;
            var result = rawResult;
            var isEnvelopeFailure = false;
            RunSpan? spanOverride = null;
            List<GuardrailFinding>? envelopeFindings = null;
            if (!string.IsNullOrEmpty(rawResult) && rawResult.StartsWith('{'))
            {
                try
                {
                    using var doc = JsonDocument.Parse(rawResult);
                    if (doc.RootElement.ValueKind == JsonValueKind.Object
                        && doc.RootElement.TryGetProperty("__sfToolEnvelope", out var envFlag)
                        && envFlag.ValueKind == JsonValueKind.True)
                    {
                        result = doc.RootElement.TryGetProperty("text", out var txt) ? txt.GetString() ?? "" : "";
                        isEnvelopeFailure = doc.RootElement.TryGetProperty("failed", out var failEl) && failEl.ValueKind == JsonValueKind.True;
                        if (doc.RootElement.TryGetProperty("guardrailFindings", out var gfEl) && gfEl.ValueKind == JsonValueKind.Array)
                        {
                            envelopeFindings = JsonSerializer.Deserialize<List<GuardrailFinding>>(gfEl.GetRawText(), JsonWireFormat.Options);
                        }
                        if (doc.RootElement.TryGetProperty("span", out var spanEl) && spanEl.ValueKind == JsonValueKind.Object)
                        {
                            var stateStr = spanEl.TryGetProperty("state", out var st) ? st.GetString() : null;
                            var kindStr = spanEl.TryGetProperty("kind", out var kd) ? kd.GetString() : null;
                            var spanKind = kindStr switch
                            {
                                "sandbox" => RunSpanKind.Sandbox,
                                "subagent" => RunSpanKind.Subagent,
                                "verification" => RunSpanKind.Verification,
                                "skill" => RunSpanKind.Skill,
                                _ => RunSpanKind.Tool,
                            };
                            spanOverride = new RunSpan(
                                spanKind,
                                run.Spans.Count,
                                stateStr == "error" || isEnvelopeFailure ? RunSpanState.Error : RunSpanState.Ok,
                                ToolName: tool.Declaration.Name,
                                Provider: spanEl.TryGetProperty("provider", out var pr) ? pr.GetString() : null,
                                SessionId: spanEl.TryGetProperty("sessionId", out var sid) ? sid.GetString() : null,
                                DurationMs: spanEl.TryGetProperty("durationMs", out var dur) ? dur.GetDouble() : null,
                                ExitCode: spanEl.TryGetProperty("exitCode", out var ec) && ec.ValueKind == JsonValueKind.Number ? ec.GetInt32() : null);
                        }
                    }
                }
                catch (JsonException)
                {
                }
            }
            // R9.4: a tool's own ToModelOutput replaces the serialization; a throw is a tool error.
            var usedModelOutput = false;
            if (tool.Declaration.ToModelOutput is { } toModelOutput && !isEnvelopeFailure)
            {
                JsonElement? outputValue = executionContext.ResultValueJson is { } valueText ? JsonDocument.Parse(valueText).RootElement.Clone() : null;
                var modelOutput = await toModelOutput(new ToModelOutputContext(toolCallId, ParseInput(inputJson) ?? ParseInput("{}")!.Value, result ?? "", outputValue)).ConfigureAwait(false);
                result = modelOutput switch
                {
                    ToolModelTextOutput textOutput => textOutput.Value,
                    ToolModelJsonOutput jsonOutput => JsonSerializer.Serialize(jsonOutput.Value),
                    _ => throw new InvalidOperationException($"ToModelOutput of tool '{tool.Declaration.Name}' must return ToolModelOutput.Text or ToolModelOutput.Json."),
                };
                usedModelOutput = true;
            }
            var isVerificationFailure = isEnvelopeFailure || (tool.Declaration.Name == "verification_gate" && (result ?? "").Contains("\"passed\":false", StringComparison.Ordinal));
            if (spanOverride is not null)
                run.RecordSpan(spanOverride);
            else
                run.AddSpan(RunSpanKind.Tool, isVerificationFailure ? RunSpanState.Error : RunSpanState.Ok, tool.Declaration.Name);
            if (executionContext.HasUnserializableResult)
            {
                var last = run.Spans[^1];
                var attributes = last.Attributes is null ? new Dictionary<string, string>() : new Dictionary<string, string>(last.Attributes);
                attributes["sf.ai.warning"] = SpanWarnings.Append(attributes.GetValueOrDefault("sf.ai.warning"), "tool_result_not_serializable");
                run.Spans[^1] = last with { Attributes = attributes };
            }
            var text = result ?? "";
            toolCall?.Finish(text, isVerificationFailure);
            var guardrails = run.Guardrails ?? _guardrails;
            if (guardrails is not null && text.Length > 0)
            {
                var inspected = await InspectWithSpanAsync(run, "untrusted", () => guardrails.InspectUntrustedDataAsync($"tool:{tool.Declaration.Name}", text, cancellationToken)).ConfigureAwait(false);
                text = inspected.ProcessedContent;
                if (envelopeFindings is { Count: > 0 })
                {
                    var combined = new List<GuardrailFinding>(envelopeFindings);
                    combined.AddRange(inspected.Findings);
                    Absorb(run, inspected with { Findings = combined });
                }
                else
                {
                    Absorb(run, inspected);
                }
                if (inspected.Findings.Count > 0 || envelopeFindings is { Count: > 0 })
                    await EmitAuditAsync(run, ComplianceAuditEventKinds.GuardrailTriggered, new { findings = run.Findings }, toolName: tool.Declaration.Name, cancellationToken: cancellationToken).ConfigureAwait(false);
            }
            else if (envelopeFindings is { Count: > 0 })
            {
                Absorb(run, new GuardrailInspectionResult(true, text, false, false, envelopeFindings));
                await EmitAuditAsync(run, ComplianceAuditEventKinds.GuardrailTriggered, new { findings = envelopeFindings }, toolName: tool.Declaration.Name, cancellationToken: cancellationToken).ConfigureAwait(false);
            }
            await EmitAuditAsync(run, ComplianceAuditEventKinds.ToolExecuted, new { toolCallId, result = text }, toolName: tool.Declaration.Name, cancellationToken: cancellationToken).ConfigureAwait(false);
            run.AddToolMessage(new RunMessage(RunMessageKind.Tool, text, ToolCallId: toolCallId, ToolName: tool.Declaration.Name, IsFailed: isVerificationFailure, ToolInputJson: inputJson),
                !isVerificationFailure && !usedModelOutput && executionContext.ResultValueJson is { } valueJson && text == valueJson ? valueJson : null);
            TrackLowConfidence(run, text, inputJson);
            if (callbackCall is not null)
            {
                var endEvent = new ToolExecutionEndEvent(callbackCall, HistorySnapshot(run), Math.Max(0, startedMs ?? handlerWatch.ElapsedMilliseconds), new ToolExecutionResult(text), ToolContextOf(run, tool.Declaration.Name));
                await InvokeCallbackAsync(run.PerRunCallbacks, c => c.OnToolExecutionEnd is { } h ? t => h(endEvent, t) : null, cancellationToken, run: run).ConfigureAwait(false);
            }
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            var failedText = ModelErrorText.RecordErrorMessage(error.Message, $"Tool '{tool.Declaration.Name}' failed.");
            var failedCode = error is AIException { Code: AIErrorCodes.ToolTimeout or AIErrorCodes.RunnerTimeout } timedOut ? timedOut.Code : AIErrorCodes.ToolHandlerFailed;
            if (callbackCall is not null)
            {
                var endEvent = new ToolExecutionEndEvent(callbackCall, HistorySnapshot(run), Math.Max(0, startedMs ?? handlerWatch.ElapsedMilliseconds),
                    new ToolExecutionError(error as AIException ?? new AIException(failedText, AIErrorCodes.ToolHandlerFailed, error)), ToolContextOf(run, tool.Declaration.Name));
                await InvokeCallbackAsync(run.PerRunCallbacks, c => c.OnToolExecutionEnd is { } h ? t => h(endEvent, t) : null, cancellationToken, run: run).ConfigureAwait(false);
            }
            toolCall?.Finish(null, failed: true);
            run.AddSpan(RunSpanKind.Tool, RunSpanState.Error, tool.Declaration.Name);
            run.AddToolMessage(new RunMessage(RunMessageKind.Tool, failedText, ToolCallId: toolCallId, ToolName: tool.Declaration.Name, IsFailed: true, ToolInputJson: inputJson), error: (failedCode, failedText));
            if (run.ToolErrorPolicy == Core.ToolErrorPolicy.Fail || error is AIException { Code: AIErrorCodes.RunnerTimeout }) run.HandlerFailed = true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The caller cancelled: the run ends as cancelled; the callers see the token.
            toolCall?.Finish(null, failed: true);
            run.AddSpan(RunSpanKind.Tool, RunSpanState.Cancelled, tool.Declaration.Name);
        }
    }

    /// <summary>
    /// The text of the failed tool result when the arguments break the tool's schema, otherwise
    /// <c>null</c>. Never throws.
    /// </summary>
    private string? InvalidInputText(ToolDeclaration declaration, string inputJson)
    {
        if (declaration.Kind != ToolKind.Dynamic && declaration.IsInputStrict == false) return null;
        JsonDocument input;
        try { input = JsonDocument.Parse(string.IsNullOrWhiteSpace(inputJson) ? "{}" : inputJson); }
        catch (JsonException) { return "Arguments invalid: / must be valid JSON"; }
        using (input)
        {
            if (!_toolSchemas.TryGetValue(declaration.Name, out var schema))
            {
                using var parsed = ToolSchemaChecks.ParseSchemaDocument(declaration.InputSchemaJson);
                schema = parsed.RootElement.Clone();
            }
            var violations = ToolInputSchema.Validate(schema, input.RootElement);
            return violations.Count == 0 ? null : "Arguments invalid: " + string.Join("; ", violations);
        }
    }

    /// <summary>
    /// Invalid arguments fail the call before approval, authorization and the handler.
    /// </summary>
    private bool RejectInvalidInput(RunState run, ToolDeclaration declaration, string toolCallId, string inputJson)
    {
        if (InvalidInputText(declaration, inputJson) is not { } text) return false;
        RecordInvalidInput(run, declaration, toolCallId, inputJson, text);
        return true;
    }

    /// <summary>
    /// Records a call whose input failed validation: an error span and a failed tool message that
    /// the model reads.
    /// </summary>
    private static void RecordInvalidInput(RunState run, ToolDeclaration declaration, string toolCallId, string inputJson, string text)
    {
        run.RecordSpan(new RunSpan(RunSpanKind.Tool, run.Spans.Count, RunSpanState.Error, declaration.Name,
            Attributes: new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["sf.ai.tool.input_invalid"] = "true",
                ["sf.ai.error.code"] = AIErrorCodes.ToolInputInvalid,
            }));
        run.AddToolMessage(new RunMessage(RunMessageKind.Tool, text, ToolCallId: toolCallId, ToolName: declaration.Name, IsFailed: true, ToolInputJson: inputJson), error: (AIErrorCodes.ToolInputInvalid, text));
    }
}
