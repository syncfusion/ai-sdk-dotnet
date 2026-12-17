using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Text;
using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The built-in agent runner. It calls a model, runs the tools the model asks for, and returns a
/// <c>RunRecord</c>.
/// </summary>
/// <remarks>
/// <para>
/// The runner adds the SDK's safety and quality features around the model call: tool authorization,
/// guardrails, context building, model routing, human approval, audit records and tracing. Each is
/// optional and enabled by setting the matching property in the object initializer.
/// </para>
/// <para>
/// Create a runner with one provider, or with a list of providers that it fails over in order.
/// The properties are read once, on the first call of a public method, so an invalid combination
/// throws <c>InvalidOperationException</c> there and on every later call.
/// </para>
/// <para>
/// When a tool requires approval, the run pauses with status <c>RunStatus.Running</c> and a pending
/// approval.
/// Call <see cref="ResumeAsync(ResumeRequest, RunOptions, CancellationToken)"/> with the decision
/// to continue it.
/// </para>
/// <para>
/// Use <see cref="RunStreamingAsync"/> to receive <c>RunUpdate</c> events while the run progresses.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Core;
///
/// // A scripted model: the first turn asks for the tool, the second gives the answer.
/// var call = new ToolCall("call-1", "get_capital", """{"country":"Italy"}""");
/// var turns = new Queue&lt;ModelTurn&gt;([
///     new ModelTurn(ToolCalls: [call]),
///     new ModelTurn(Text: "The capital of Italy is Rome."),
/// ]);
/// var capital = ContractTool.Create&lt;CapitalInput, string&gt;(
///     "get_capital", "Looks up a capital city.", (input, ct) =&gt; Task.FromResult("Rome"));
///
/// var runner = new SfRunner(new DelegateProvider
/// {
///     Complete = (messages, tools, ct) =&gt; Task.FromResult(turns.Dequeue()),
/// })
/// {
///     Tools = [capital],
/// };
///
/// var result = await runner.GenerateAsync("What is the capital of Italy?");
/// Console.WriteLine(result.Text); // The capital of Italy is Rome.
/// Console.WriteLine(result.Status); // Completed
///
/// public sealed record CapitalInput(string Country);
/// </code>
/// </example>
/// <seealso cref="InstructionsContext"/>
public sealed partial class SfRunner : IRunner
{
    Task<RunRecord> IRunner.RunAsync(string userText, CancellationToken cancellationToken) =>
        RunAsync(userText, cancellationToken: cancellationToken);

    IAsyncEnumerable<RunUpdate> IRunner.RunStreamingAsync(string userText, CancellationToken cancellationToken) =>
        RunStreamingAsync(userText, cancellationToken: cancellationToken);


    IAsyncEnumerable<RunUpdate> IRunner.ResumeStreamingAsync(string runId, string toolCallId, ApprovalDecision decision, CancellationToken cancellationToken) =>
        ResumeStreamingAsync(runId, toolCallId, decision, cancellationToken: cancellationToken);

    Task<RunRecord> IRunner.ResumeAsync(string runId, string toolCallId, ApprovalDecision decision, CancellationToken cancellationToken) =>
        ResumeAsync(runId, toolCallId, decision, cancellationToken: cancellationToken);

    /// <summary>
    /// The runner identifier stored in <c>RunRecord.Runner</c>: <c>syncfusion-runner</c>.
    /// </summary>
    /// <seealso cref="SfRunner"/>
    public const string RunnerId = "syncfusion-runner";

    /// <summary>
    /// The default for <see cref="ModelCallTimeoutMs"/>: 120000 milliseconds.
    /// </summary>
    /// <seealso cref="ModelCallTimeoutMs"/>
    public const int DefaultModelCallTimeoutMs = 120000;

    private const int MaxRetainedDecidedRuns = 100;

    // Live spans and metrics; null unless the telemetry option was given.
    private RunTelemetry? _telemetry;

    private Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, Task<ModelTurn>> _model = null!;

    private Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, IAsyncEnumerable<ModelChunk>>? _streamingModel;

    private Func<string?, Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, IAsyncEnumerable<ModelChunk>>?>? _streamingModelResolver;

    private Func<string?, Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, Task<ModelTurn>>?>? _modelResolver;

    private bool _isLocalOrOnPrem;

    private readonly IReadOnlyList<IAIProvider> _providers;

    private readonly bool _hasSingleProvider;

    private IReadOnlyDictionary<string, IAIProvider>? _providersByName;

    private IReadOnlyList<StopCondition>? _stopWhen;

    private int? _maxInputCharacters;

    private string? _instructions;

    private ModelCallSettings? _defaultCallSettings;

    private InstructionsProvider? _instructionsProvider;

    private FollowUpSuggestionsOptions? _followUpSuggestions;

    private const int SuggestionMaxLength = 80;

    private const int SuggestionMaxCount = 10;

    private const int SuggestionAnswerChars = 4000;

    private static readonly TimeSpan SuggestionDefaultTimeout = TimeSpan.FromSeconds(3);

    private const int DefaultStopSteps = 20;

    private static readonly TimeSpan PauseTtl = TimeSpan.FromHours(24);

    // How often, at most, a new pause drops the paused runs whose time is up.
    private static readonly TimeSpan PauseSweepInterval = TimeSpan.FromMinutes(1);

    private long _nextPauseSweepTicks;

    private Dictionary<string, (ToolDeclaration Declaration, Func<string, CancellationToken, Task<string>> Handler)> _tools = new();

    private readonly ConcurrentDictionary<string, RunState> _paused = new(StringComparer.Ordinal);

    private readonly ConcurrentDictionary<string, RunState> _decidedRuns = new(StringComparer.Ordinal);

    private readonly ConcurrentQueue<string> _decidedRunOrder = new();

    private readonly ConcurrentDictionary<string, SemaphoreSlim> _resumeLocks = new(StringComparer.Ordinal);

    private readonly ConcurrentDictionary<string, int> _resumeLockRefCounts = new(StringComparer.Ordinal);

    private TimeProvider _timeProvider = TimeProvider.System;

    private Func<string> _newId = null!;

    private TenantIdentityContext? _identity;

    private IToolAuthorizationEnforcer? _authorization;

    private IGuardrailPipeline? _guardrails;

    private IComplianceAuditSink? _auditSink;

    private IContextEngine? _contextEngine;

    private IRouteEngine? _router;

    private RouteOptions _routing = new();

    private OutputSchema? _output;

    private string? _outputSchemaJson;

    private bool _strictOutput;

    private bool _includeRawUsage;

    private readonly Dictionary<string, JsonElement> _toolSchemas = new(StringComparer.Ordinal);

    private JsonElement? _outputSchema;

    private RunnerIdentity? _runnerIdentity;

    private int? _lastSequenceNumber;

    private IA2UiCatalogPalette? _a2uiPalette;

    private Func<long> _clockMs = null!;

    private bool _spanTiming;

    private bool _reasoningEvents;

    private bool _stepEvents;

    private ToolErrorPolicy? _toolErrorPolicy;

    private PrepareStep? _prepareStep;

    private ToolApproval? _toolApproval;

    private int _toolCallConcurrency;

    private RepairToolCall? _repairToolCall;

    private string? _defaultProvider;

    /// <summary>
    /// Where <c>GenerateAsync</c> and <c>Stream</c> collect the last model turn's provider
    /// metadata; set in the async flow of the run that reads it.
    /// </summary>
    private readonly AsyncLocal<TurnCapture?> _capture = new();

    private readonly AsyncLocal<System.Runtime.CompilerServices.StrongBox<System.Runtime.ExceptionServices.ExceptionDispatchInfo?>?> _thrownSink = new();

    private UpdateHandler? _callbacks;

    private readonly ConcurrentDictionary<string, CallbackState> _callbackStates = new(StringComparer.Ordinal);

    private string? _defaultModelId;

    private IReadOnlyDictionary<string, string>? _modelSpanAttributes;

    private OutcomeRecord? _outcome;

    private ModelRetryOptions _retry = null!;

    private int _modelCallTimeoutMs;

    private RunTimeouts? _timeout;

    private int? _maxRunTokens;

    private readonly object _initLock = new();

    private volatile bool _initialized;

    private ExceptionDispatchInfo? _initFailure;

    private IEnumerable<RunnerTool>? _givenTools;

    /// <summary>
    /// Loads earlier messages of a thread and saves each turn. Internal: no store implementation
    /// ships in V1.
    /// </summary>
    internal IThreadStore? ThreadStore { get => _givenThreadStore ?? (_givenOpsStore as IThreadStore); init => _givenThreadStore = value; }

    /// <summary>
    /// Saves each finished run and loads a thread's earlier runs. Internal: no store implementation
    /// ships in V1.
    /// </summary>
    internal IAgentOpsStore? OpsStore { get => _givenOpsStore ?? (_givenThreadStore as IAgentOpsStore); init => _givenOpsStore = value; }

    private IThreadStore? _givenThreadStore;

    private IAgentOpsStore? _givenOpsStore;

    /// <summary>
    /// The random source for backoff jitter, from 0 up to but not including 1. Replaced in tests.
    /// </summary>
    internal Func<double> Jitter { get; set; } = Random.Shared.NextDouble;

    /// <summary>
    /// Creates a runner that calls one provider.
    /// </summary>
    /// <remarks>
    /// The constructor reads nothing but <paramref name="provider"/>. Set the other settings as
    /// properties in an object initializer; they are read on the first call of a public method.
    /// </remarks>
    /// <example>
    /// <code>
    /// var runner = new SfRunner(new OpenAIProvider { Name = "openai", ModelId =
    /// "&lt;model-id&gt;", ApiKey = apiKey })
    /// {
    ///     Instructions = "Answer briefly.",
    ///     Tools = [capital],
    /// };
    /// </code>
    /// </example>
    /// <param name="provider">
    /// The provider that answers every model call.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="provider"/> is <c>null</c>.
    /// </exception>
    /// <seealso cref="SfRunner(IReadOnlyList{IAIProvider})"/>
    /// <seealso cref="DelegateProvider"/>
    public SfRunner(IAIProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        _providers = [provider];
        _hasSingleProvider = true;
    }

    /// <summary>
    /// Creates a runner that calls the providers you pass, and fails over from one to the next in
    /// order.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Without <see cref="RouteOptions.Order"/> in <see cref="Routing"/> the runner calls only
    /// <see cref="DefaultProviderName"/>, or the one provider when there is one. With it, the first
    /// listed provider is the primary and a provider that exhausts the <see cref="Retry"/> policy
    /// on a
    /// retryable failure hands over to the next. A provider that is not listed is never called.
    /// Nothing fails over after output has started, after a non-retryable error or after a
    /// cancellation.
    /// </para>
    /// <para>
    /// The runner copies <paramref name="providers"/> when it is created, and
    /// <see cref="RouteOptions.Order"/> when it is first used. It makes no network call.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// var runner = new SfRunner(
    ///     [new OpenAIProvider { Name = "primary", ModelId = "&lt;model-id&gt;", ApiKey = apiKey },
    ///      new OllamaProvider { Name = "local", ModelId = "&lt;model-id&gt;",
    ///          Endpoint = new Uri("http://localhost:11434") }])
    /// {
    ///     Routing = new RouteOptions { Order = ["primary", "local"] },
    /// };
    /// </code>
    /// </example>
    /// <param name="providers">
    /// The providers. Names must be unique and not blank.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="providers"/> is <c>null</c>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="providers"/> is empty.
    /// </exception>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    /// <seealso cref="RouteOptions"/>
    public SfRunner(IReadOnlyList<IAIProvider> providers)
    {
        ArgumentNullException.ThrowIfNull(providers);
        _providers = providers.ToList();
    }

    /// <summary>
    /// Gets the tools the model may call, each with its handler. Default: <c>null</c>, for none.
    /// The runner copies the sequence when it is set.
    /// </summary>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    /// <seealso cref="SfRunner(IReadOnlyList{IAIProvider})"/>
    public IEnumerable<RunnerTool>? Tools { get => _givenTools; init => _givenTools = value?.ToList(); }

    /// <summary>
    /// Gets the clock for timestamps. Default: <c>null</c>, for the system clock.
    /// </summary>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    /// <seealso cref="SfRunner(IReadOnlyList{IAIProvider})"/>
    public TimeProvider? TimeProvider { get; init; }

    /// <summary>
    /// Gets the function that creates run identifiers. Default: <c>null</c>, for random GUIDs.
    /// </summary>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    /// <seealso cref="SfRunner(IReadOnlyList{IAIProvider})"/>
    public Func<string>? CreateId { get; init; }

    /// <summary>
    /// Gets the user the runs belong to. Default: <c>null</c>.
    /// </summary>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    /// <seealso cref="SfRunner(IReadOnlyList{IAIProvider})"/>
    public TenantIdentityContext? Identity { get; init; }

    /// <summary>
    /// Gets the check of which tools the user may see, run and approve. Default: <c>null</c>, for
    /// no checks.
    /// </summary>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    /// <seealso cref="SfRunner(IReadOnlyList{IAIProvider})"/>
    public IToolAuthorizationEnforcer? Authorization { get; init; }

    /// <summary>
    /// Gets the checks of prompts, tool data and answers for unsafe content. Default:
    /// <c>null</c>, for no checks.
    /// </summary>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    /// <seealso cref="SfRunner(IReadOnlyList{IAIProvider})"/>
    public IGuardrailPipeline? Guardrails { get; init; }

    /// <summary>
    /// Gets the engine that builds the context for each run. Default: <c>null</c>, for none.
    /// </summary>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    /// <seealso cref="SfRunner(IReadOnlyList{IAIProvider})"/>
    public IContextEngine? ContextEngine { get; init; }

    /// <summary>
    /// Gets your own route engine, used instead of the built-in one. It cannot be set together
    /// with <see cref="Routing"/>. Default: <c>null</c>.
    /// </summary>
    /// <seealso cref="Routing"/>
    /// <seealso cref="SfRunner(IReadOnlyList{IAIProvider})"/>
    public IRouteEngine? Router { get; init; }

    /// <summary>
    /// Gets the routing options: set <see cref="RouteOptions.Order"/> to list the candidates of a
    /// provider list. With a single provider, setting <see cref="RouteOptions.Order"/> throws on
    /// the first call; the other fields, such as <see cref="RouteOptions.PinnedItemIds"/> and
    /// <see cref="RouteOptions.TokenBudget"/>, still apply to the context. Default: <c>null</c>.
    /// </summary>
    /// <seealso cref="DefaultProviderName"/>
    /// <seealso cref="SfRunner(IReadOnlyList{IAIProvider})"/>
    public RouteOptions? Routing { get; init; }

    /// <summary>
    /// Gets the name of the provider to call when there is no order. Setting it with a single
    /// provider throws on the first call. Default: <c>null</c>.
    /// </summary>
    /// <seealso cref="Routing"/>
    /// <seealso cref="SfRunner(IReadOnlyList{IAIProvider})"/>
    public string? DefaultProviderName { get; init; }

    /// <summary>
    /// Gets the function that returns a millisecond counter used for span timing. Default:
    /// <c>null</c>, for the system timer.
    /// </summary>
    /// <seealso cref="IsSpanTimingEnabled"/>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    public Func<long>? TimestampMs { get; init; }

    /// <summary>
    /// Gets what the final answer must be (<see cref="OutputSchema"/>).
    /// Default: <c>null</c>, for plain text. A run can replace it with
    /// <see cref="RunOptions.OutputSchema"/>.
    /// </summary>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    /// <seealso cref="SfRunner(IReadOnlyList{IAIProvider})"/>
    public OutputSchema? OutputSchema { get; init; }

    /// <summary>
    /// Gets whether to ask for strict structured output where the provider supports it. Default:
    /// <c>false</c>.
    /// </summary>
    /// <seealso cref="Output"/>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    public bool IsStrictOutput { get; init; }

    /// <summary>
    /// Gets whether to fill <c>Raw</c> on each step with the provider's usage
    /// object. It is not persisted. Default: <c>false</c>.
    /// </summary>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    /// <seealso cref="SfRunner(IReadOnlyList{IAIProvider})"/>
    public bool ShouldIncludeRawUsage { get; init; }

    /// <summary>
    /// Gets the identity to write into the run record. Default: <c>null</c>, for the built-in
    /// runner.
    /// </summary>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    /// <seealso cref="SfRunner(IReadOnlyList{IAIProvider})"/>
    public RunnerIdentity? RunnerIdentity { get; init; }

    /// <summary>
    /// Gets the sequence number of the last emitted event. Default: <c>null</c>.
    /// </summary>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    /// <seealso cref="SfRunner(IReadOnlyList{IAIProvider})"/>
    public int? LastSequenceNumber { get; init; }

    /// <summary>
    /// Gets the sink that receives compliance audit records. Default: <c>null</c>, for no audit
    /// log.
    /// </summary>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    /// <seealso cref="SfRunner(IReadOnlyList{IAIProvider})"/>
    public IComplianceAuditSink? AuditSink { get; init; }

    /// <summary>
    /// Gets the UI components the model may generate. Default: <c>null</c>, for none.
    /// </summary>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    /// <seealso cref="SfRunner(IReadOnlyList{IAIProvider})"/>
    public IA2UiCatalogPalette? A2UiPalette { get; init; }

    /// <summary>
    /// Gets the extra attributes to record on model spans. Default: <c>null</c>.
    /// </summary>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    /// <seealso cref="SfRunner(IReadOnlyList{IAIProvider})"/>
    public IReadOnlyDictionary<string, string>? ModelSpanAttributes { get; init; }

    /// <summary>
    /// Gets the business outcome to write into the run record. Default: <c>null</c>.
    /// </summary>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    /// <seealso cref="SfRunner(IReadOnlyList{IAIProvider})"/>
    public OutcomeRecord? Outcome { get; init; }

    /// <summary>
    /// Gets the conditions checked after each step whose tool calls have results. Any true one
    /// ends the run <c>Completed</c>. An empty list means no limit. Default: <c>null</c>, which
    /// means <c>StopConditions.IsStepCount(20)</c>.
    /// </summary>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    /// <seealso cref="SfRunner(IReadOnlyList{IAIProvider})"/>
    public IReadOnlyList<StopCondition>? StopWhen { get; init; }

    /// <summary>
    /// Gets whether to write <c>StartMs</c> and a measured
    /// <c>DurationMs</c> on spans. Default: <c>null</c>, which turns it on when
    /// <see cref="TimestampMs"/> is set.
    /// </summary>
    /// <seealso cref="TimestampMs"/>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    public bool? IsSpanTimingEnabled { get; init; }

    /// <summary>
    /// Gets the settings for follow-up questions that the model suggests after each answer.
    /// Default: <c>null</c>, for none.
    /// </summary>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    /// <seealso cref="SfRunner(IReadOnlyList{IAIProvider})"/>
    public FollowUpSuggestionsOptions? FollowUpSuggestions { get; init; }

    /// <summary>
    /// Gets the system prompt sent on every model call. A run can replace it. It is not a message
    /// and is not stored in the run. Default: <c>null</c>.
    /// </summary>
    /// <seealso cref="InstructionsProvider"/>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    public string? Instructions { get; init; }

    /// <summary>
    /// Gets whether to emit the model's reasoning as a <c>reasoning.start</c>,
    /// <c>reasoning.delta</c>, <c>reasoning.end</c> block instead of <c>text.delta { reasoning
    /// }</c>.
    /// Reasoning is not passed through output guardrails. Default: <c>false</c>.
    /// </summary>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    /// <seealso cref="SfRunner(IReadOnlyList{IAIProvider})"/>
    public bool ShouldEmitReasoningEvents { get; init; }

    /// <summary>
    /// Gets the longest input, in characters, the runner accepts. A longer input fails with
    /// <c>runner.input_too_long</c> before any model call. Default: <c>null</c>, for no limit.
    /// </summary>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    /// <seealso cref="SfRunner(IReadOnlyList{IAIProvider})"/>
    public int? MaxInputCharacters { get; init; }

    /// <summary>
    /// Gets how a model call that fails with a rate-limit, server or timeout error is retried
    /// before the router fails over. Default: <c>null</c>, for <c>new ModelRetryOptions()</c>: 3
    /// attempts, 500 ms first delay, 20 000 ms longest delay, full jitter. Nothing is retried
    /// after the model streamed text, and tools are never re-run.
    /// </summary>
    /// <seealso cref="ModelCallTimeoutMs"/>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    public ModelRetryOptions? Retry { get; init; }

    /// <summary>
    /// Gets the longest one model call may take, in milliseconds. A call that takes longer ends as
    /// <c>Timeout</c> and is retried like any timeout. Default:
    /// <see cref="DefaultModelCallTimeoutMs"/>.
    /// </summary>
    /// <seealso cref="Retry"/>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    public int ModelCallTimeoutMs { get; init; } = DefaultModelCallTimeoutMs;

    /// <summary>
    /// Gets the time limits (<see cref="RunTimeouts"/>): <c>TotalMs</c> caps the run and fails it
    /// with <c>runner.timeout</c>, <c>ChunkMs</c> bounds the gap between streamed pieces,
    /// <c>ToolMs</c> and <c>Tools["&lt;name&gt;Ms"]</c> bound a tool call. Default: <c>null</c>,
    /// for no limits.
    /// </summary>
    /// <seealso cref="ModelCallTimeoutMs"/>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    public RunTimeouts? Timeout { get; init; }

    /// <summary>
    /// Gets the most tokens a run may use. Before each model call, the tokens already used plus an
    /// estimate of the next request must fit; if not, the run fails with
    /// <c>QuotaExceeded</c> and the error code
    /// <c>runner.token_budget_exceeded</c>. Default: <c>null</c>, for no limit.
    /// </summary>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    /// <seealso cref="SfRunner(IReadOnlyList{IAIProvider})"/>
    public int? MaxRunTokens { get; init; }

    /// <summary>
    /// Gets the function that computes the system prompt once per run, for example per tenant. A
    /// run's own <c>Instructions</c> or <see cref="Instructions"/> takes precedence over it. If it
    /// throws, the run fails with <c>ModelError</c> and code
    /// <c>runner.instructions_failed</c> before any model call. Default: <c>null</c>.
    /// </summary>
    /// <seealso cref="Instructions"/>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    public InstructionsProvider? InstructionsProvider { get; init; }

    /// <summary>
    /// Gets the live spans and metrics while a run executes. They reach a listener only when the
    /// host enables the <c>Syncfusion.AI</c> source and meter. Default: <c>null</c>, for none.
    /// </summary>
    /// <seealso cref="TelemetryOptions"/>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    public TelemetryOptions? Telemetry { get; init; }

    /// <summary>
    /// Gets the sampling and length settings for every model call. A run or a scope can override
    /// them. Default: <c>null</c>, for the provider defaults.
    /// </summary>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    /// <seealso cref="SfRunner(IReadOnlyList{IAIProvider})"/>
    public ModelCallSettings? DefaultCallSettings { get; init; }

    /// <summary>
    /// Gets the functions called at the start and end of a run, a step, a model call and a tool
    /// call. Default: <c>null</c>, for none.
    /// </summary>
    /// <seealso cref="UpdateHandler"/>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    public UpdateHandler? UpdateHandler { get; init; }

    /// <summary>
    /// Gets whether to emit <c>step.started</c> and <c>step.finished</c> around each step of a
    /// run. A run can override it with <see cref="RunOptions.ShouldEmitStepEvents"/>. Default:
    /// <c>false</c>.
    /// </summary>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    /// <seealso cref="SfRunner(IReadOnlyList{IAIProvider})"/>
    public bool ShouldEmitStepEvents { get; init; }

    /// <summary>
    /// Gets what a tool handler that throws does: FeedBack gives the model the redacted message
    /// and goes on, Fail fails the run with <c>tool.handler_failed</c>. Default: <c>null</c>,
    /// which means FeedBack for a run and Fail for a tool action.
    /// </summary>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    /// <seealso cref="SfRunner(IReadOnlyList{IAIProvider})"/>
    public ToolErrorPolicy? ToolErrorPolicy { get; init; }

    /// <summary>
    /// Gets the function that runs before each model call and may change it: the provider, tools,
    /// messages, instructions, settings and contexts. A run's <see cref="RunOptions.PrepareStep"/>
    /// replaces it. A throw fails the run with <c>runner.step_hook_failed</c>. Default:
    /// <c>null</c>.
    /// </summary>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    /// <seealso cref="SfRunner(IReadOnlyList{IAIProvider})"/>
    public PrepareStep? PrepareStep { get; init; }

    /// <summary>
    /// Gets the function that decides, before each tool call runs, whether it runs, waits for a
    /// person or is denied. A run's <see cref="RunOptions.ToolApproval"/> replaces it. Default:
    /// <c>null</c>, which leaves the decision to <c>RequiresApproval</c>.
    /// </summary>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    /// <seealso cref="SfRunner(IReadOnlyList{IAIProvider})"/>
    public ToolApproval? ToolApproval { get; init; }

    /// <summary>
    /// Gets how many tool handlers of one step run at once. At least 1; <c>int.MaxValue</c> for no
    /// limit. Default: 1, one at a time.
    /// </summary>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    /// <seealso cref="SfRunner(IReadOnlyList{IAIProvider})"/>
    public int ToolCallConcurrency { get; init; } = 1;

    /// <summary>
    /// Gets the function called once for a call to an unknown or inactive tool, or with invalid
    /// input. A run's <see cref="RunOptions.RepairToolCall"/> replaces it. Default: <c>null</c>.
    /// </summary>
    /// <seealso cref="SfRunner(IAIProvider)"/>
    /// <seealso cref="SfRunner(IReadOnlyList{IAIProvider})"/>
    public RepairToolCall? RepairToolCall { get; init; }

    /// <summary>
    /// Gets a provider this runner was created with, by name. It makes no network call.
    /// </summary>
    /// <param name="name">The provider's name. It is case-sensitive.</param>
    /// <returns>
    /// The provider, or <c>null</c> when the name is unknown.
    /// </returns>
    /// <seealso cref="RouteOptions"/>
    public IAIProvider? GetProvider(string name) =>
        name is null ? null : _providers.FirstOrDefault(provider => string.Equals(provider.Name, name, StringComparison.Ordinal));

    /// <summary>
    /// Reads the properties and builds the derived state, once. A failure is kept and thrown again
    /// by every later call.
    /// </summary>
    internal void EnsureInitialized()
    {
        if (_initialized) return;
        lock (_initLock)
        {
            if (_initialized) return;
            _initFailure?.Throw();
            try
            {
                Initialize();
            }
            catch (Exception ex)
            {
                _initFailure = ExceptionDispatchInfo.Capture(ex);
                throw;
            }
            _initialized = true;
        }
    }

    private void Initialize()
    {
        if (_hasSingleProvider)
        {
            if (DefaultProviderName is not null) throw new InvalidOperationException("DefaultProviderName is only used with a list of providers.");
            if (Routing?.Order is not null) throw new InvalidOperationException("Routing.Order is only used with a list of providers.");
        }

        CallSettingsRules.ValidateCallSettings(DefaultCallSettings);
        _defaultCallSettings = DefaultCallSettings;
        _callbacks = UpdateHandler;
        _stepEvents = ShouldEmitStepEvents;
        _toolErrorPolicy = ToolErrorPolicy;
        _prepareStep = PrepareStep;
        _toolApproval = ToolApproval;
        _toolCallConcurrency = ValidateConcurrency(ToolCallConcurrency);
        _repairToolCall = RepairToolCall;
        _retry = Retry ?? new ModelRetryOptions();
        if (_retry.MaxAttempts < 1)
            throw new ArgumentOutOfRangeException(nameof(Retry), _retry.MaxAttempts, "Retry.MaxAttempts must be an integer >= 1.");
        if (_retry.Jitter is not ("full" or "none"))
            throw new ArgumentException($"Retry.Jitter must be \"full\" or \"none\", got \"{_retry.Jitter}\".", nameof(Retry));
        if (ModelCallTimeoutMs < 1)
            throw new ArgumentOutOfRangeException(nameof(ModelCallTimeoutMs), ModelCallTimeoutMs, "ModelCallTimeoutMs must be at least 1.");
        _modelCallTimeoutMs = ModelCallTimeoutMs;
        _timeout = Timeout?.Validated();
        if (MaxRunTokens is < 1)
            throw new ArgumentOutOfRangeException(nameof(MaxRunTokens), MaxRunTokens, "MaxRunTokens must be an integer >= 1.");
        _maxRunTokens = MaxRunTokens;
        _instructions = Instructions;
        _instructionsProvider = InstructionsProvider;
        _reasoningEvents = ShouldEmitReasoningEvents;
        _spanTiming = IsSpanTimingEnabled ?? TimestampMs is not null;
        if (FollowUpSuggestions is not null)
        {
            if (FollowUpSuggestions.Count is < 1 or > SuggestionMaxCount)
                throw new ArgumentOutOfRangeException(nameof(FollowUpSuggestions), FollowUpSuggestions.Count, $"FollowUpSuggestions.Count must be from 1 to {SuggestionMaxCount}.");
            if (FollowUpSuggestions.Timeout is { } t && t <= TimeSpan.Zero)
                throw new ArgumentOutOfRangeException(nameof(FollowUpSuggestions), t, "FollowUpSuggestions.Timeout must be positive.");
        }
        _followUpSuggestions = FollowUpSuggestions;
        _stopWhen = StopWhen;
        if (MaxInputCharacters is < 1)
            throw new ArgumentOutOfRangeException(nameof(MaxInputCharacters), MaxInputCharacters, "MaxInputCharacters must be an integer >= 1.");
        _maxInputCharacters = MaxInputCharacters;

        _contextEngine = ContextEngine;
        _clockMs = TimestampMs ?? (() => System.Diagnostics.Stopwatch.GetTimestamp() * 1000 / System.Diagnostics.Stopwatch.Frequency);
        _identity = Identity;
        _authorization = Authorization;
        _guardrails = Guardrails;
        _auditSink = AuditSink;
        _strictOutput = IsStrictOutput;
        _includeRawUsage = ShouldIncludeRawUsage;
        _output = OutputSchema is not null && IsStrictOutput ? OutputSchema with { IsStrict = true } : OutputSchema;
        var outputSchemaJson = OutputSchema?.SchemaJson;
        _outputSchemaJson = outputSchemaJson;
        _runnerIdentity = RunnerIdentity;
        _lastSequenceNumber = LastSequenceNumber;
        _a2uiPalette = A2UiPalette;
        _modelSpanAttributes = ModelSpanAttributes;
        _outcome = Outcome;
        BindProviders();

        var tools = (_givenTools ?? []).ToList();
        foreach (var declared in tools)
        {
            if (!ToolNamePattern.IsMatch(declared.Declaration.Name))
                throw new AIException($"Tool '{declared.Declaration.Name}' is invalid: use 1 to 64 letters, digits, '_', '.' or '-'.", AIErrorCodes.ToolInvalidName);
        }
        var duplicate = tools.GroupBy(tool => tool.Declaration.Name).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null) throw new AIException($"Tool '{duplicate.Key}' is registered more than once.", AIErrorCodes.ToolDuplicateName);
        _tools = tools.ToDictionary(tool => tool.Declaration.Name, tool => (tool.Declaration, tool.Handler));
        foreach (var registered in _tools.Values)
        {
            using var parsedSchema = ToolSchemaChecks.ParseSchemaDocument(registered.Declaration.InputSchemaJson);
            ToolSchemaChecks.AssertToolSchema($"Tool '{registered.Declaration.Name}'", parsedSchema.RootElement, ToolSchemaKeywordMode.Reject);
            _toolSchemas[registered.Declaration.Name] = parsedSchema.RootElement.Clone();
            ToolSchemaChecks.AssertInputExamples(registered.Declaration, parsedSchema.RootElement);
        }
        if (outputSchemaJson is not null)
        {
            using var parsedOutput = ToolSchemaChecks.ParseSchemaDocument(outputSchemaJson);
            ToolSchemaChecks.AssertToolSchema("Output schema", parsedOutput.RootElement, ToolSchemaKeywordMode.Reject);
            _outputSchema = parsedOutput.RootElement.Clone();
        }
        _timeProvider = TimeProvider ?? System.TimeProvider.System;
        _newId = CreateId ?? (() => Guid.NewGuid().ToString());
        _telemetry = Telemetry is null ? null : new RunTelemetry(Telemetry, _clockMs);
        UsageTelemetry.Track(_streamingModel is null ? UsageTelemetry.Runner : UsageTelemetry.StreamingRunner);
        if (_tools.Count > 0) UsageTelemetry.Track(UsageTelemetry.ToolCalling);
    }

    /// <summary>
    /// Binds the model functions, the router and the route options from the provider or the
    /// provider list.
    /// </summary>
    private void BindProviders()
    {
        if (_hasSingleProvider)
        {
            var provider = _providers[0];
            _model = ProviderFunctions.CompleteOf(provider);
            _streamingModel = ProviderFunctions.StreamOf(provider);
            _defaultProvider = string.IsNullOrEmpty(provider.Name) ? null : provider.Name;
            _defaultModelId = string.IsNullOrEmpty(provider.ModelId) ? null : provider.ModelId;
            _isLocalOrOnPrem = provider.IsLocalOrOnPrem;
            _router = Router;
            _routing = Routing ?? new RouteOptions();
            return;
        }

        var setup = ProviderListSetup.Create(_providers, DefaultProviderName, Routing, hasCustomRouter: Router is not null);
        _providersByName = setup.ByName;
        _model = setup.Model;
        _modelResolver = setup.ModelResolver;
        _streamingModelResolver = setup.StreamingModelResolver;
        _defaultProvider = setup.DefaultProvider;
        _defaultModelId = setup.DefaultModelId;
        _router = Router ?? setup.Router;
        _routing = setup.Routing;
    }

    /// <summary>
    /// Whether the provider with this name, in a provider list, runs on the device or on premises.
    /// </summary>
    private bool IsLocalProvider(string? name) =>
        _providersByName is null || (name is not null && _providersByName.TryGetValue(name, out var provider) && provider.IsLocalOrOnPrem);
}
