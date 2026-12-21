// Coded SDK errors. Every code is listed in contract/schema/error-codes.json;
// a test fails when source throws a code that is missing there.

namespace Syncfusion.AI.Contract;

/// <summary>
/// The error codes the SDK can throw, from <c>contract/schema/error-codes.json</c>.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
///
/// Console.WriteLine(AIErrorCodes.ProviderRateLimited); // provider.rate_limited
/// Console.WriteLine(AIErrorCodes.GetDocsPath(AIErrorCodes.ProviderRateLimited));
/// // errors/provider-rate-limited/
/// </code>
/// </example>
/// <seealso cref="RunCanceledException"/>
public static class AIErrorCodes
{
    /// <summary>
    /// <c>provider.credentials_missing</c>: the provider has no API key, endpoint or client
    /// callback.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string ProviderCredentialsMissing = "provider.credentials_missing";
    /// <summary>
    /// <c>provider.auth_rejected</c>: the provider answered 401 or 403.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string ProviderAuthRejected = "provider.auth_rejected";
    /// <summary>
    /// <c>provider.rate_limited</c>: the provider answered 429.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string ProviderRateLimited = "provider.rate_limited";
    /// <summary>
    /// <c>provider.model_not_found</c>: the provider answered 404 for the model.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string ProviderModelNotFound = "provider.model_not_found";
    /// <summary>
    /// <c>provider.unreachable</c>: the request got no answer.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string ProviderUnreachable = "provider.unreachable";
    /// <summary>
    /// <c>provider.kind_unknown</c>: the provider kind is not one the SDK knows.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string ProviderKindUnknown = "provider.kind_unknown";
    /// <summary>
    /// <c>provider.gateway_string_blocked</c>: an external gateway was used without
    /// <c>AllowExternalGateway</c>.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string ProviderGatewayStringBlocked = "provider.gateway_string_blocked";
    /// <summary>
    /// <c>proxy.client_key_forbidden</c>: a client request in Client Proxy Mode carried a model API
    /// key header.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string ProxyClientKeyForbidden = "proxy.client_key_forbidden";
    /// <summary>
    /// <c>tool.schema_invalid</c>: a tool's parameter schema is not valid.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string ToolSchemaInvalid = "tool.schema_invalid";
    /// <summary>
    /// <c>tool.handler_failed</c>: a tool handler threw.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string ToolHandlerFailed = "tool.handler_failed";
    /// <summary>
    /// <c>proxy.request_too_large</c>: the request body is larger than the proxy allows.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string ProxyRequestTooLarge = "proxy.request_too_large";
    /// <summary>
    /// <c>proxy.input_too_long</c>: the user input is longer than the proxy allows.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string ProxyInputTooLong = "proxy.input_too_long";
    /// <summary>
    /// <c>proxy.rate_limited</c>: the user sent more requests in a minute than the proxy allows.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string ProxyRateLimited = "proxy.rate_limited";
    /// <summary>
    /// <c>proxy.too_many_concurrent_runs</c>: the user or tenant has the most runs the proxy allows
    /// at once.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string ProxyTooManyConcurrentRuns = "proxy.too_many_concurrent_runs";
    /// <summary>
    /// <c>runner.input_too_long</c>: the input is longer than the <c>maxInputCharacters</c> of the
    /// runner.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string RunnerInputTooLong = "runner.input_too_long";
    /// <summary>
    /// <c>runner.token_budget_exceeded</c>: the next model call would take the run over its
    /// <c>maxRunTokens</c> budget.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string RunnerTokenBudgetExceeded = "runner.token_budget_exceeded";
    /// <summary>
    /// <c>runner.provider_config_invalid</c>: the <c>providers</c>, <c>defaultProviderName</c> or
    /// <c>routing.Order</c> a runner was given do not make a valid provider list.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string RunnerProviderConfigInvalid = "runner.provider_config_invalid";
    /// <summary>
    /// <c>tool.invalid_name</c>: a tool was registered, or the model called it, with a name that
    /// providers do not accept.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string ToolInvalidName = "tool.invalid_name";
    /// <summary>
    /// <c>provider.not_registered</c>: the run named a provider that was never registered with the
    /// connector.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string ProviderNotRegistered = "provider.not_registered";
    /// <summary>
    /// <c>thread.store_missing</c>: a run was resumed or cancelled by thread id, but the runner
    /// has no thread store.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string ThreadStoreMissing = "thread.store_missing";
    /// <summary>
    /// <c>structured.invalid_schema</c>: the output schema cannot be used for structured output,
    /// for
    /// example its root is not an object.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string StructuredInvalidSchema = "structured.invalid_schema";
    /// <summary>
    /// <c>guardrail.not_evaluated</c>: a safety stage did not look at the content and the host
    /// asked the run to fail.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string GuardrailNotEvaluated = "guardrail.not_evaluated";
    /// <summary>
    /// <c>eval.pack_unknown</c>: the <c>--pack</c> name is not a scorer pack.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string EvalPackUnknown = "eval.pack_unknown";
    /// <summary>
    /// <c>pricing.invalid</c>: a model price is negative or not a finite number.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string PricingInvalid = "pricing.invalid";
    /// <summary>
    /// <c>tool.input_invalid</c>: the model called a tool with arguments the tool's input schema
    /// rejects.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string ToolInputInvalid = "tool.input_invalid";
    /// <summary>
    /// <c>tool.schema_unsupported_keyword</c>: a tool input schema uses a keyword the SDK does not
    /// check, or an unsafe pattern.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string ToolSchemaUnsupportedKeyword = "tool.schema_unsupported_keyword";
    /// <summary>
    /// <c>runner.instructions_failed</c>: the function that computes a run's instructions threw.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string RunnerInstructionsFailed = "runner.instructions_failed";

    /// <summary>
    /// <c>provider.stream_malformed</c>: the provider's streamed answer could not be read, for
    /// example it ended inside a tool call's arguments.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string ProviderStreamMalformed = "provider.stream_malformed";

    /// <summary>
    /// <c>structured.partial_not_allowed</c>: a partial value from a structured streaming run was
    /// used as tool input.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string StructuredPartialNotAllowed = "structured.partial_not_allowed";

    /// <summary>
    /// <c>provider.server_error</c>: the provider answered HTTP 500, 502, 503 or 504, or reported
    /// an overload.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string ProviderServerError = "provider.server_error";

    /// <summary>
    /// <c>provider.content_filtered</c>: the provider's content filter blocked the request.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string ProviderContentFiltered = "provider.content_filtered";

    /// <summary>
    /// <c>provider.context_length_exceeded</c>: the request is longer than the model's context
    /// window.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string ProviderContextLengthExceeded = "provider.context_length_exceeded";

    /// <summary>
    /// <c>provider.invalid_request</c>: the provider rejected the request as invalid.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string ProviderInvalidRequest = "provider.invalid_request";

    /// <summary>
    /// <c>runner.timeout</c>: the run reached its total time limit.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string RunnerTimeout = "runner.timeout";

    /// <summary>
    /// <c>runner.policy_blocked</c>: a policy blocked the run.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string RunnerPolicyBlocked = "runner.policy_blocked";

    /// <summary>
    /// <c>runner.quota_exceeded</c>: the tenant quota is used up.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string RunnerQuotaExceeded = "runner.quota_exceeded";

    /// <summary>
    /// <c>runner.verification_failed</c>: the answer failed verification.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string RunnerVerificationFailed = "runner.verification_failed";

    /// <summary>
    /// <c>runner.interrupted</c>: the run was interrupted.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string RunnerInterrupted = "runner.interrupted";

    /// <summary>
    /// <c>runner.step_hook_failed</c>: a function that shapes the run threw.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string RunnerStepHookFailed = "runner.step_hook_failed";

    /// <summary>
    /// <c>runner.context_invalid</c>: a tool's context does not match its schema.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string RunnerContextInvalid = "runner.context_invalid";

    /// <summary>
    /// <c>runner.aborted</c>: the run was cancelled.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string RunnerAborted = "runner.aborted";

    /// <summary>
    /// <c>provider.timeout</c>: the model call timed out.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string ProviderTimeout = "provider.timeout";

    /// <summary>
    /// <c>provider.stream_timeout</c>: the provider's stream stalled.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string ProviderStreamTimeout = "provider.stream_timeout";

    /// <summary>
    /// <c>provider.call_failed</c>: the model call failed.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string ProviderCallFailed = "provider.call_failed";

    /// <summary>
    /// <c>tool.timeout</c>: a tool ran too long.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string ToolTimeout = "tool.timeout";

    /// <summary>
    /// <c>tool.denied</c>: a tool call was denied.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string ToolDenied = "tool.denied";

    /// <summary>
    /// <c>tool.not_found</c>: the model called a tool that is not available.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string ToolNotFound = "tool.not_found";

    /// <summary>
    /// <c>tool.duplicate_name</c>: a tool name is registered twice.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string ToolDuplicateName = "tool.duplicate_name";

    /// <summary>
    /// <c>structured.output_invalid</c>: the structured output is not valid.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public const string StructuredOutputInvalid = "structured.output_invalid";

    /// <summary>
    /// Every code, in the order of <c>error-codes.json</c>.
    /// </summary>
    /// <seealso cref="AIErrorCodes"/>
    public static IReadOnlyList<string> All { get; } =
    [
        ProviderCredentialsMissing,
        ProviderAuthRejected,
        ProviderRateLimited,
        ProviderModelNotFound,
        ProviderUnreachable,
        ProviderKindUnknown,
        ProviderGatewayStringBlocked,
        ProxyClientKeyForbidden,
        ToolSchemaInvalid,
        ToolHandlerFailed,
        ProxyRequestTooLarge,
        ProxyInputTooLong,
        ProxyRateLimited,
        ProxyTooManyConcurrentRuns,
        RunnerInputTooLong,
        RunnerTokenBudgetExceeded,
        GuardrailNotEvaluated,
        EvalPackUnknown,
        PricingInvalid,
        ToolInputInvalid,
        ToolSchemaUnsupportedKeyword,
        ProviderStreamMalformed,
        StructuredPartialNotAllowed,
        RunnerInstructionsFailed,
        ProviderServerError,
        ProviderContentFiltered,
        ProviderContextLengthExceeded,
        ProviderInvalidRequest,
        RunnerTimeout,
        RunnerPolicyBlocked,
        RunnerQuotaExceeded,
        RunnerVerificationFailed,
        RunnerInterrupted,
        RunnerStepHookFailed,
        RunnerContextInvalid,
        RunnerAborted,
        ProviderTimeout,
        ProviderStreamTimeout,
        ProviderCallFailed,
        ToolTimeout,
        ToolDenied,
        ToolNotFound,
        ToolDuplicateName,
        StructuredOutputInvalid,
        RunnerProviderConfigInvalid,
        ToolInvalidName,
        ProviderNotRegistered,
        ThreadStoreMissing,
        StructuredInvalidSchema,
    ];

    /// <summary>
    /// The guide page for a code, relative to the guide root, as <c>docsPath</c> in
    /// <c>error-codes.json</c>.
    /// </summary>
    /// <param name="code">
    /// A code from <see cref="All"/>.
    /// </param>
    /// <returns>
    /// A path such as <c>errors/provider-auth-rejected/</c>.
    /// </returns>
    /// <seealso cref="AIErrorCodes"/>
    public static string GetDocsPath(string code) => $"errors/{code.Replace('.', '-').Replace('_', '-')}/";
}
