using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The run state members of <see cref="SfRunner"/>.
/// </summary>
/// <seealso cref="RunOptions"/>
public sealed partial class SfRunner
{
    /// <summary>
    /// Where the tool calls of one model turn start in the run's messages, and that turn's text
    /// (RG-12).
    /// </summary>
    private sealed record ToolStepInfo(int Start, string? Text, bool IsRecorded);

    private sealed class RunState(
        string id,
        string startedAt,
        string? threadId,
        string? scope,
        RunnerIdentity? runnerIdentity,
        int? lastSequenceNumber,
        OutcomeRecord? outcome = null,
        IGuardrailPipeline? guardrails = null)
    {
        /// <summary>
        /// The tool calls of the latest model turn, kept for the history snapshot a handler gets,
        /// also after an approval (RG-12).
        /// </summary>
        public ToolStepInfo? ToolStep { get; set; }

        /// <summary>
        /// Gets whether this run is not recorded in the conversation store.
        /// </summary>
        public bool Ephemeral { get; set; }

        /// <summary>
        /// Gets or sets the call settings of this run: the runner's defaults with the run's values
        /// over them. Kept for a resume.
        /// </summary>
        public ModelCallSettings? CallSettings { get; set; }

        /// <summary>
        /// Whether this run emits step events (RG-11).
        /// </summary>
        public bool ShouldEmitStepEvents { get; set; }

        /// <summary>
        /// The callbacks of this run's own options, or <c>null</c>.
        /// </summary>
        public UpdateHandler? PerRunCallbacks { get; set; }

        /// <summary>
        /// The step that has started and not finished, with the tool call ids it requested (RG-11).
        /// </summary>
        public (int Index, List<string> ToolCallIds)? OpenStep { get; set; }

        /// <summary>
        /// True while the output repair call runs: it keeps the length cap but not the temperature
        /// (RG-02 D6).
        /// </summary>
        public bool IsRepairCall { get; set; }

        /// <summary>
        /// True once the first model call of this run segment ran (RG-09 D2).
        /// </summary>
        public bool ToolChoiceUsed { get; set; }

        /// <summary>
        /// The sorted, comma-joined warning codes for <c>sf.ai.warning</c>, or <c>null</c>.
        /// </summary>
        public string? Warning { get; set; }

        /// <summary>
        /// Gets or sets the last model turn's provider metadata. It is never written to the run
        /// record.
        /// </summary>
        public IReadOnlyDictionary<string, JsonObject>? ProviderMetadata { get; set; }

        /// <summary>
        /// Gets or sets the schema of a structured streaming run, which replaces the runner's
        /// output schema, or <c>null</c>.
        /// </summary>
        public StructuredRun? Structured { get; set; }
        /// <summary>
        /// Gets or sets what to do when a tool call starts waiting for a person, or <c>null</c>
        /// without telemetry.
        /// </summary>
        public Action<string, string>? OnApprovalRequested { get; set; }

        /// <summary>
        /// Gets whether this run runs one chosen tool and never calls the model.
        /// </summary>
        public bool DirectToolAction { get; set; }

        /// <summary>
        /// Gets or sets what a throwing tool handler does in this run.
        /// </summary>
        public ToolErrorPolicy ToolErrorPolicy { get; set; }

        /// <summary>
        /// Gets or sets whether a tool failure must fail the run.
        /// </summary>
        public bool HandlerFailed { get; set; }

        public string Id { get; } = id;
        public string StartedAt { get; } = startedAt;
        public string? ThreadId { get; } = threadId;
        public IGuardrailPipeline? Guardrails { get; set; } = guardrails;
        public RunnerIdentity Runner { get; } = runnerIdentity ?? new RunnerIdentity(RunnerId, RunnerKind.Default);
        public int SequenceNumber { get; set; }

        /// <summary>
        /// Gets or sets how many reasoning blocks this run has opened. It names the next block id.
        /// </summary>
        public int ReasoningBlocks { get; set; }

        /// <summary>
        /// Gets or sets whether the current model turn already sent its reasoning as live events.
        /// </summary>
        public bool ReasoningStreamedLive { get; set; }
        public int PromptIndex { get; set; }
        public IReadOnlyList<StopCondition>? StopWhen { get; set; }
        /// <summary>
        /// The run's runtime context. Never recorded; a resume sets it again.
        /// </summary>
        public object? RuntimeContext { get; set; }
        /// <summary>
        /// The run's tools context, by tool name. Never recorded; a resume sets it again.
        /// </summary>
        public IReadOnlyDictionary<string, JsonElement>? ToolsContext { get; set; }
        public PrepareStep? PrepareStep { get; set; }
        public IReadOnlyList<string>? ActiveTools { get; set; }
        public ToolApproval? ToolApproval { get; set; }
        public int ToolCallConcurrency { get; set; } = 1;
        public bool? RecordInputs { get; set; }
        public bool? RecordOutputs { get; set; }
        public RepairToolCall? RepairToolCall { get; set; }
        /// <summary>
        /// What <c>PrepareStep</c> returned for the coming model call; replaced before each call.
        /// </summary>
        public PrepareStepResult? StepOverride { get; set; }
        public OutputSchema? Output { get; set; }
        public string? OutputSchemaJson => Structured?.SchemaJson ?? Output?.SchemaJson;
        public bool IsJsonOutput => Structured is null && Output?.Kind == OutputKind.Json;
        public IReadOnlyList<RunMessage>? ModelHistoryPrefix { get; set; }
        public string? Instructions { get; set; }
        public string? ResolvedInstructions { get; set; }
        public Dictionary<string, string> Attributes { get; } = new(StringComparer.Ordinal);
        public string? ContextBlock { get; set; }
        public Queue<(string EventKind, object Payload)> PendingUpdates { get; } = new();
        public List<RunMessage> Messages { get; } = [];
        public List<RunSpan> Spans { get; } = [];
        public List<ApprovalEvent> Approvals { get; } = [];
        public List<(ApprovalRequest Approval, string InputJson)> Pending { get; } = [];
        public List<UIDefinition> UiDefinitions { get; } = [];
        public ModelTokenCounts? TokenCounts { get; set; }
        public HashSet<string> Visible { get; set; } = [];
        /// <summary>
        /// The tools of this run: the runner's tools and the per-run tools (RG-13).
        /// </summary>
        public Dictionary<string, (ToolDeclaration Declaration, Func<string, CancellationToken, Task<string>> Handler)> Tools { get; set; } = new(StringComparer.Ordinal);
        /// <summary>
        /// The declaration hash of each per-run tool, kept with a paused run. Never recorded (RG-13
        /// D4).
        /// </summary>
        public Dictionary<string, string>? RunToolHashes { get; set; }
        public List<GuardrailFinding> Findings { get; } = [];
        // "<stage>:<reason>" for each safety stage that did not evaluate, in the order first seen,
        // without repeats.
        public List<string> NotEvaluatedStages { get; } = [];
        public bool Tainted { get; set; }
        public Dictionary<string, double> LowConfidenceDocuments { get; } = new(StringComparer.Ordinal);
        public DateTimeOffset? PausedExpiresAt { get; set; }
        public IReadOnlyList<string>? Suggestions { get; set; }
        public bool Blocked { get; set; }
        public bool RequiresLocalModel { get; set; }
        public bool ForceRouteToLocalModel { get; set; }
        public bool LocalOnly { get; set; }
        public RunStatus TerminalStatus { get; set; } = RunStatus.Completed;
        public RunFailureKind? FailureReason { get; set; }
        // Why the run failed, when the cause is known where it fails; ToRecord fills the rest from
        // FailureReason.
        public RunError? RunError { get; set; }
        public RouteProvider? Route { get; set; }
        public string? ActiveReservationId { get; set; }
        public Dictionary<string, string>? PendingRouterSpanAttributes { get; set; }
        public int PendingRouterFallbackHops { get; set; }
        public Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, Task<ModelTurn>>? ActiveModel { get; set; }
        public ContextReport? ContextReport { get; set; }
        public string? ContextFingerprint { get; set; }

        /// <summary>
        /// Tokens used by the run's finished model calls (actual usage).
        /// </summary>
        public int TokensUsed { get; set; }
        /// <summary>
        /// Gets or sets the run's time limits: the runner's with the run's own fields over them.
        /// </summary>
        public RunTimeouts? Timeout { get; set; }
        /// <summary>
        /// The timestamp of the run's first model call, for <c>timeout.TotalMs</c>.
        /// </summary>
        public long? FirstModelCallTimestamp { get; set; }
        /// <summary>
        /// The timestamp the run started, for <c>timeout.TotalMs</c> on tools and instructions.
        /// </summary>
        public long? StartTimestamp { get; set; }
        /// <summary>
        /// Set for the last model call when it was retried: its attempt number and the wait before
        /// it.
        /// </summary>
        public (int Attempt, int DelayMs)? AttemptInfo { get; set; }

        /// <summary>
        /// Gets or sets when the current streamed model call started (a <see cref="TimeProvider"/>
        /// timestamp), or <c>null</c> when the call does not stream.
        /// </summary>
        public long? CallStartTimestamp { get; set; }

        /// <summary>
        /// Gets or sets the milliseconds from the start of the current streamed call to its first
        /// text or reasoning piece, or <c>null</c>.
        /// </summary>
        public long? FirstTokenMs { get; set; }
        /// <summary>
        /// Set when a guardrail error span already records the stop before a model call, so no
        /// model span follows.
        /// </summary>
        public bool BudgetStopped { get; set; }

        public void QueueUpdate(string eventKind, object payload)
        {
            lock (PendingUpdates)
                PendingUpdates.Enqueue((eventKind, payload));
        }

        /// <summary>
        /// True when the last model turn already sent its text as <c>text.delta</c> events.
        /// </summary>
        public bool Streamed { get; set; }

        /// <summary>
        /// The text streamed by the last model turn, as sent in its <c>text.delta</c> events.
        /// </summary>
        public string StreamedText { get; set; } = "";

        /// <summary>
        /// Sends a streamed text chunk to the live channel of <c>ExecuteModelTurnLiveAsync</c>;
        /// <c>null</c> when no live loop runs.
        /// </summary>
        public Action<string>? LiveText { get; set; }

        private Func<long>? _timingClock;
        private long _timingOrigin;
        private long _timingMark;

        // The first clock read is the run start. A span covers the time since the
        // previous span ended
        // (the runner is sequential): StartMs is that moment, DurationMs the gap to now. A declared
        // DurationMs stays.
        public void StartTiming(Func<long> clock)
        {
            _timingClock = clock;
            _timingOrigin = _timingMark = clock();
        }

        public void ResumeTiming()
        {
            if (_timingClock is not null) _timingMark = _timingClock();
        }

        public void RecordSpan(RunSpan span)
        {
            if (_timingClock is not null)
            {
                var end = _timingClock();
                span = span with
                {
                    StartMs = Math.Max(0, _timingMark - _timingOrigin),
                    DurationMs = span.DurationMs ?? Math.Max(0, end - _timingMark),
                };
                _timingMark = end;
            }
            Spans.Add(span);
            PendingUpdates.Enqueue((RunUpdateEventKinds.SpanRecorded, new { span }));
        }

        public void RecordRouterSpan(RunSpan span) => RecordSpan(span);

        public void AddSpan(RunSpanKind kind, RunSpanState state, string? toolName = null, ModelTokenCounts? tokenCounts = null) =>
            RecordSpan(new RunSpan(kind, Spans.Count, state, toolName, TokenCounts: tokenCounts));

        // The coded error of the last failed model call, copied onto the failed model span.
        public AIException? ModelError { get; set; }

        public void AddModelErrorSpan()
        {
            if (BudgetStopped)
            {
                BudgetStopped = false;
                ModelError = null;
                return;
            }
            var error = ModelError;
            ModelError = null;
            var attributes = new Dictionary<string, string>(StringComparer.Ordinal);
            if (error is not null)
            {
                attributes["sf.ai.error.code"] = error.Code;
                attributes["sf.ai.error.message"] = ModelErrorText.SpanErrorMessage(error);
            }
            AddAttemptAttributes(attributes);
            RecordSpan(new RunSpan(RunSpanKind.Model, Spans.Count, RunSpanState.Error, Attributes: attributes.Count > 0 ? attributes : null, FinishReason: FinishReason.Error));
        }

        /// <summary>
        /// Adds <c>sf.ai.attempt</c> (and <c>sf.ai.retry_delay_ms</c>) for the last model call,
        /// only when it was retried (design D3).
        /// </summary>
        public void AddAttemptAttributes(Dictionary<string, string> attributes)
        {
            if (AttemptInfo is not { } info) return;
            attributes["sf.ai.attempt"] = info.Attempt.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (info.DelayMs > 0)
                attributes["sf.ai.retry_delay_ms"] = info.DelayMs.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        public void AddToolMessage(RunMessage message, string? valueJson = null, (string Code, string Message)? error = null, bool isDenied = false)
        {
            Messages.Add(message);
            PendingUpdates.Enqueue((RunUpdateEventKinds.ToolResult, new
            {
                toolCallId = message.ToolCallId,
                toolName = message.ToolName,
                text = message.Text,
                failed = message.IsFailed ? (bool?)true : null,
                value = valueJson is null ? (JsonElement?)null : JsonDocument.Parse(valueJson).RootElement.Clone(),
                error = error is { } e ? new { code = e.Code, message = e.Message } : null,
                denied = isDenied ? (bool?)true : null,
            }));
        }

        // The run attributes: the instructions hash and length, and the safety stages that did not
        // evaluate (honest results).
        private Dictionary<string, string>? RunAttributes()
        {
            if (Attributes.Count == 0 && NotEvaluatedStages.Count == 0) return null;
            var merged = new Dictionary<string, string>(Attributes, StringComparer.Ordinal);
            if (NotEvaluatedStages.Count > 0) merged["sf.ai.guardrail.not_evaluated"] = string.Join(",", NotEvaluatedStages);
            return merged;
        }

        public RunRecord ToRecord(RunStatus status, RunFailureKind? failureReason = null) => new(
            RunRecord.CurrentSchemaVersion,
            Id,
            Runner,
            StartedAt,
            status,
            new JsonValueList<RunMessage>(Messages),
            new JsonValueList<RunSpan>(Spans),
            ThreadId: ThreadId,
            Scope: scope,
            Approvals: Approvals.Count > 0 ? new JsonValueList<ApprovalEvent>(Approvals) : null,
            PendingApprovals: Pending.Count > 0 ? new JsonValueList<ApprovalRequest>(Pending.Select(item => item.Approval)) : null,
            FailureReason: failureReason,
            GuardrailFindings: Findings.Count > 0 ? new JsonValueList<GuardrailFinding>(Findings) : null,
            Attributes: RunAttributes(),
            ContextFingerprint: ContextFingerprint,
            ContextReport: ContextReport,
            LastSequenceNumber: lastSequenceNumber,
            UIDefinitions: UiDefinitions.Count > 0 ? new JsonValueList<UIDefinition>(UiDefinitions) : null,
            Outcome: status == RunStatus.Completed ? outcome : null,
            Suggestions: status == RunStatus.Completed && Suggestions is { Count: > 0 } ? new JsonValueList<string>(Suggestions) : null,
            Error: status == RunStatus.Failed ? RunError ?? DefaultRunError(failureReason) : null);

        private static RunError DefaultRunError(RunFailureKind? reason) => reason switch
        {
            RunFailureKind.ModelError => new RunError(AIErrorCodes.ProviderCallFailed, "The model call failed."),
            RunFailureKind.ToolError => new RunError(AIErrorCodes.ToolHandlerFailed, "A tool failed."),
            RunFailureKind.Timeout => new RunError(AIErrorCodes.ProviderTimeout, "The model call timed out."),
            RunFailureKind.SchemaInvalid => new RunError(AIErrorCodes.StructuredOutputInvalid, "The structured output is not valid."),
            RunFailureKind.QuotaExceeded => new RunError(AIErrorCodes.RunnerQuotaExceeded, "The tenant quota is used up."),
            RunFailureKind.VerificationFailed => new RunError(AIErrorCodes.RunnerVerificationFailed, "The answer failed verification."),
            RunFailureKind.Interrupted => new RunError(AIErrorCodes.RunnerInterrupted, "The run was interrupted."),
            _ => new RunError(AIErrorCodes.RunnerPolicyBlocked, "A policy blocked the run."),
        };
    }
}
