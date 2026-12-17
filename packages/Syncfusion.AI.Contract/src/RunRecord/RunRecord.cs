using System.Text.Json.Serialization;

namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// The complete record of one agent run: messages, trace, approvals, cost-related details and
    /// outcome.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <see cref="RunRecord"/> is the central type of the SDK. Every runner and adapter produces
    /// one, and the
    /// same JSON shape is used by the .NET and TypeScript SDKs so a run can be saved in one and
    /// replayed in the other.
    /// </para>
    /// <para>
    /// Serialize with <see cref="JsonWireFormat.Options"/> so the output follows the canonical
    /// format.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// var run = await runner.RunAsync("Summarize the open tickets");
    /// Console.WriteLine($"{run.Status}: {run.Messages.Count} messages, {run.Spans.Count} spans");
    /// string json = JsonSerializer.Serialize(run, JsonWireFormat.Options);
    /// </code>
    /// </example>
    /// <param name="SchemaVersion">
    /// Version of the record schema.
    /// </param>
    /// <param name="Id">
    /// Unique run identifier.
    /// </param>
    /// <param name="Runner">
    /// The runner that produced this record.
    /// </param>
    /// <param name="StartedAt">
    /// Start time as an RFC 3339 UTC timestamp.
    /// </param>
    /// <param name="Status">
    /// The run state.
    /// </param>
    /// <param name="Messages">
    /// The transcript.
    /// </param>
    /// <param name="Spans">
    /// The trace of timed steps.
    /// </param>
    /// <param name="SourceRunId">
    /// Run this one was copied or resumed from, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="ThreadId">
    /// Conversation thread identifier, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="SessionId">
    /// Session identifier, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="Scope">
    /// Scope such as tenant or workspace, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="Approvals">
    /// Decisions on tool approvals, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="PendingApprovals">
    /// Approvals still waiting for a decision, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="FailureReason">
    /// Why the run failed, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="ContextFingerprint">
    /// Fingerprint of the context sent to the model, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="GuardrailFindings">
    /// Findings reported by guardrails, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="Attributes">
    /// Extra string attributes, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="ContextReport">
    /// Report of how context was resolved, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="LastSequenceNumber">
    /// Sequence number of the last emitted <see cref="RunUpdate"/>, or <c>null</c>. Defaults to
    /// <c>null</c>.
    /// </param>
    /// <param name="UIDefinitions">
    /// Generated UI definitions, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="TenantId">
    /// Tenant identifier, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="UserId">
    /// User identifier, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="IsPinnedFixture">
    /// <c>true</c> when the record is a pinned test fixture. Defaults to <c>false</c>.
    /// </param>
    /// <param name="Outcome">
    /// Business outcome, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="Suggestions">
    /// Follow-up prompts the model proposed after the final answer; only on a
    /// completed run whose runner was asked for them, otherwise <c>null</c>. Defaults to
    /// <c>null</c>.
    /// </param>
    /// <param name="Error">
    /// Why the run failed (a stable code and a message), set only when <paramref name="Status"/> is
    /// <see cref="RunStatus.Failed"/>, otherwise <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <seealso cref="RunMessage"/>
    /// <seealso cref="RunSpan"/>
    /// <seealso cref="IRunner"/>
    public sealed record RunRecord(
        int SchemaVersion,
        string Id,
        RunnerIdentity Runner,
        string StartedAt,
        RunStatus Status,
        [property: JsonConverter(typeof(JsonValueListConverter<RunMessage>))] IReadOnlyList<RunMessage> Messages,
        [property: JsonConverter(typeof(JsonValueListConverter<RunSpan>))] IReadOnlyList<RunSpan> Spans,
        string? SourceRunId = null,
        string? ThreadId = null,
        string? SessionId = null,
        string? Scope = null,
        [property: JsonConverter(typeof(JsonValueListConverter<ApprovalEvent>))] IReadOnlyList<ApprovalEvent>? Approvals = null,
        [property: JsonConverter(typeof(JsonValueListConverter<ApprovalRequest>))] IReadOnlyList<ApprovalRequest>? PendingApprovals = null,
        RunFailureKind? FailureReason = null,
        string? ContextFingerprint = null,
        [property: JsonConverter(typeof(JsonValueListConverter<GuardrailFinding>))] IReadOnlyList<GuardrailFinding>? GuardrailFindings = null,
        IReadOnlyDictionary<string, string>? Attributes = null,
        ContextReport? ContextReport = null,
        int? LastSequenceNumber = null,
        [property: JsonConverter(typeof(JsonValueListConverter<UIDefinition>))][property: System.Text.Json.Serialization.JsonPropertyName("uiDefinitions")] IReadOnlyList<UIDefinition>? UIDefinitions = null,
        string? TenantId = null,
        string? UserId = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool IsPinnedFixture = false,
        OutcomeRecord? Outcome = null,
        [property: JsonConverter(typeof(JsonValueListConverter<string>))] IReadOnlyList<string>? Suggestions = null,
        RunError? Error = null)
    {
        /// <summary>
        /// The record schema version this SDK writes. It is <c>1</c>, and equals
        /// <c>schemaVersion</c> in <c>@syncfusion/ai-contract</c>.
        /// </summary>
        /// <seealso cref="RunRecord"/>
        public const int CurrentSchemaVersion = 1;
    }
}
