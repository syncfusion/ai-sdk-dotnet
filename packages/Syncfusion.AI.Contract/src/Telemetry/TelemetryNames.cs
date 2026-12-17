namespace Syncfusion.AI.Contract;

/// <summary>
/// The span, attribute and metric names the SDK emits, live and exported
/// (gs3-observability-and-telemetry-privacy). A convention change is an
/// edit to this one table. <c>contract/fixtures/telemetry/cases.json</c> lists the same names, and
/// <c>TELEMETRY_NAMES</c> in
/// <c>@syncfusion/ai-contract</c> is the same table.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
///
/// // Pass the name to OpenTelemetry's AddSource and AddMeter to receive the SDK's data.
/// Console.WriteLine(TelemetryNames.SourceName); // Syncfusion.AI
/// </code>
/// </example>
/// <seealso cref="RunSpan"/>
public static class TelemetryNames
{
    /// <summary>The version of the OpenTelemetry GenAI semantic conventions the names follow. They
    /// are in Development status upstream.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string SemconvVersion = "1.41.0";

    /// <summary>The name of the activity source and the meter: <c>Syncfusion.AI</c>. Enable them
    /// with <c>AddSource</c> and <c>AddMeter</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string SourceName = "Syncfusion.AI";

    /// <summary>The span of a run.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string RunSpan = "sf.ai.run";
    /// <summary>The prefix of the span of a tool call that waits for a person.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string ApprovalSpan = "sf.ai.approval";
    /// <summary>The span of a guardrail stage.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string GuardrailSpan = "sf.ai.guardrail";

    /// <summary><c>gen_ai.operation.name</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string OperationName = "gen_ai.operation.name";
    /// <summary><c>gen_ai.provider.name</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string ProviderName = "gen_ai.provider.name";
    /// <summary><c>gen_ai.request.model</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string RequestModel = "gen_ai.request.model";
    /// <summary><c>gen_ai.request.temperature</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string RequestTemperature = "gen_ai.request.temperature";
    /// <summary><c>gen_ai.request.top_p</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string RequestTopP = "gen_ai.request.top_p";
    /// <summary><c>gen_ai.request.max_tokens</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string RequestMaxTokens = "gen_ai.request.max_tokens";
    /// <summary><c>gen_ai.response.model</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string ResponseModel = "gen_ai.response.model";
    /// <summary><c>gen_ai.response.id</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string ResponseId = "gen_ai.response.id";
    /// <summary><c>gen_ai.response.finish_reasons</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string ResponseFinishReasons = "gen_ai.response.finish_reasons";
    /// <summary><c>gen_ai.usage.input_tokens</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string UsageInputTokens = "gen_ai.usage.input_tokens";
    /// <summary><c>gen_ai.usage.output_tokens</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string UsageOutputTokens = "gen_ai.usage.output_tokens";
    /// <summary><c>gen_ai.token.type</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string TokenType = "gen_ai.token.type";
    /// <summary><c>gen_ai.prompt.name</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string PromptName = "gen_ai.prompt.name";
    /// <summary><c>gen_ai.prompt.version</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string PromptVersion = "gen_ai.prompt.version";
    /// <summary><c>gen_ai.system_instructions</c>. Content: only when content recording is
    /// on.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string SystemInstructions = "gen_ai.system_instructions";
    /// <summary><c>gen_ai.agent.name</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string AgentName = "gen_ai.agent.name";
    /// <summary><c>gen_ai.agent.id</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string AgentId = "gen_ai.agent.id";
    /// <summary><c>gen_ai.agent.description</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string AgentDescription = "gen_ai.agent.description";
    /// <summary><c>gen_ai.conversation.id</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string ConversationId = "gen_ai.conversation.id";
    /// <summary><c>gen_ai.tool.name</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string ToolName = "gen_ai.tool.name";
    /// <summary><c>gen_ai.tool.call.id</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string ToolCallId = "gen_ai.tool.call.id";
    /// <summary><c>gen_ai.tool.type</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string ToolType = "gen_ai.tool.type";
    /// <summary><c>gen_ai.tool.description</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string ToolDescription = "gen_ai.tool.description";
    /// <summary><c>gen_ai.input.messages</c>. Content: only when content recording is on.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string InputMessages = "gen_ai.input.messages";
    /// <summary><c>gen_ai.output.messages</c>. Content: only when content recording is
    /// on.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string OutputMessages = "gen_ai.output.messages";
    /// <summary><c>gen_ai.tool.call.arguments</c>. Content: only when content recording is
    /// on.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string ToolCallArguments = "gen_ai.tool.call.arguments";
    /// <summary><c>gen_ai.tool.call.result</c>. Content: only when content recording is
    /// on.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string ToolCallResult = "gen_ai.tool.call.result";
    /// <summary><c>gen_ai.data_source.id</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string DataSourceId = "gen_ai.data_source.id";
    /// <summary><c>gen_ai.retrieval.top_k</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string RetrievalTopK = "gen_ai.retrieval.top_k";
    /// <summary><c>gen_ai.retrieval.query.text</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string RetrievalQueryText = "gen_ai.retrieval.query.text";
    /// <summary><c>gen_ai.retrieval.documents</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string RetrievalDocuments = "gen_ai.retrieval.documents";
    /// <summary><c>error.type</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string ErrorType = "error.type";
    /// <summary><c>sf.ai.trace_redacted</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string TraceRedacted = "sf.ai.trace_redacted";
    /// <summary><c>sf.ai.run.id</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string RunId = "sf.ai.run.id";
    /// <summary><c>sf.ai.run.status</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string RunStatus = "sf.ai.run.status";
    /// <summary><c>sf.ai.failure_reason</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string RunFailureKind = "sf.ai.failure_reason";
    /// <summary><c>sf.ai.tenant.id</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string TenantId = "sf.ai.tenant.id";
    /// <summary><c>sf.ai.feature</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string Feature = "sf.ai.feature";
    /// <summary><c>sf.ai.attempt</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string Attempt = "sf.ai.attempt";
    /// <summary><c>sf.ai.cost.estimated_usd</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string CostEstimatedUsd = "sf.ai.cost.estimated_usd";
    /// <summary><c>sf.ai.approval.result</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string ApprovalResultKind = "sf.ai.approval.result";
    /// <summary><c>sf.ai.guardrail.stage</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string GuardrailStage = "sf.ai.guardrail.stage";
    /// <summary><c>sf.ai.guardrail.state</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string GuardrailState = "sf.ai.guardrail.state";
    /// <summary><c>sf.ai.guardrail.findings</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string GuardrailFindings = "sf.ai.guardrail.findings";
    /// <summary><c>sf.ai.guardrail.blocked</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string GuardrailBlocked = "sf.ai.guardrail.blocked";
    /// <summary><c>sf.ai.guardrail.category</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string GuardrailCategory = "sf.ai.guardrail.category";
    /// <summary><c>sf.ai.guardrail.action</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string GuardrailActionKind = "sf.ai.guardrail.action";
    /// <summary><c>sf.ai.error.code</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string ErrorCode = "sf.ai.error.code";
    /// <summary><c>sf.ai.proxy.reason</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string ProxyReason = "sf.ai.proxy.reason";

    /// <summary><c>sf.ai.runs</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string MetricRuns = "sf.ai.runs";
    /// <summary><c>sf.ai.run.duration</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string MetricRunDuration = "sf.ai.run.duration";
    /// <summary><c>gen_ai.client.token.usage</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string MetricTokenUsage = "gen_ai.client.token.usage";
    /// <summary><c>gen_ai.client.operation.duration</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string MetricOperationDuration = "gen_ai.client.operation.duration";
    /// <summary><c>sf.ai.cost.usd</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string MetricCost = "sf.ai.cost.usd";
    /// <summary><c>sf.ai.errors</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string MetricErrors = "sf.ai.errors";
    /// <summary><c>sf.ai.guardrail.findings</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string MetricGuardrailFindings = "sf.ai.guardrail.findings";
    /// <summary><c>sf.ai.proxy.refusals</c>.</summary>
    /// <seealso cref="TelemetryNames"/>
    public const string MetricProxyRefusals = "sf.ai.proxy.refusals";
}
