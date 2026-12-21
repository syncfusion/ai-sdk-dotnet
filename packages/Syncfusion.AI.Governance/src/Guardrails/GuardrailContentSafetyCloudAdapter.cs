using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Governance;

/// <summary>
/// Optional cloud content-safety filter bridge (Azure AI Content Safety / AWS Bedrock Guardrails)
/// when air-gapped mode is disabled.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Governance;
///
/// // A stand-in for the outside service, so the example makes no network call.
/// var adapter = new GuardrailContentSafetyCloudAdapter(new GuardrailContentSafetyCloudOptions
/// {
///     IsAirGapped = false,
///     RemoteEvaluator = (text, stage, ct) =&gt;
///     {
///         var finding = new GuardrailFinding(
///             "injection", GuardrailCategoryKind.PromptInjection, GuardrailSeverity.High,
///             GuardrailActionKind.BlockRun, "flagged");
///         return Task.FromResult&lt;IReadOnlyList&lt;GuardrailFinding&gt;&gt;([finding]);
///     },
/// });
///
/// var findings = await adapter.EvaluateAsync("some text");
/// Console.WriteLine(findings.Count); // 1
/// </code>
/// </example>
/// <seealso cref="IGuardrailContentSafetyFilter"/>
public sealed class GuardrailContentSafetyCloudAdapter : IGuardrailContentSafetyFilter
{
    private readonly Func<string, string, CancellationToken, Task<IReadOnlyList<GuardrailFinding>>>? _remoteEvaluator;
    private readonly bool _airGappedMode;

    /// <summary>
    /// Creates the adapter.
    /// </summary>
    /// <param name="settings">
    /// Whether the adapter is air-gapped and the cloud call, or <c>null</c> for an air-gapped
    /// adapter.
    /// </param>
    /// <seealso cref="GuardrailCustomPiiDescriptor"/>
    /// <seealso cref="GuardrailContentSafetyCloudOptions"/>
    public GuardrailContentSafetyCloudAdapter(GuardrailContentSafetyCloudOptions? settings = null)
    {
        _airGappedMode = settings?.IsAirGapped ?? true;
        _remoteEvaluator = settings?.RemoteEvaluator;
    }

    /// <summary>
    /// Gets whether the adapter never calls a cloud service.
    /// </summary>
    /// <seealso cref="GuardrailContentSafetyCloudAdapter"/>
    public bool IsAirGapped => _airGappedMode;

    /// <summary>
    /// Gets whether the adapter can look at content. In air-gapped mode, or without a service, it
    /// is <c>not_evaluated</c>, and
    /// <see cref="EvaluateAsync"/> finds nothing because it did not look.
    /// </summary>
    /// <seealso cref="GuardrailContentSafetyCloudAdapter"/>
    /// <seealso cref="GuardrailEvaluationState"/>
    public GuardrailEvaluationState EvaluationState =>
        _airGappedMode ? GuardrailEvaluationState.CreateNotEvaluated(GuardrailNotEvaluatedCodes.AirGapped)
        : _remoteEvaluator is null ? GuardrailEvaluationState.CreateNotEvaluated(GuardrailNotEvaluatedCodes.NoEvaluator)
        : GuardrailEvaluationState.Evaluated;

    /// <summary>
    /// Checks a text for unsafe content.
    /// </summary>
    /// <param name="text">
    /// The text.
    /// </param>
    /// <param name="stage">
    /// The stage of the call. The default is <c>input</c>.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// The findings. In air-gapped mode no cloud service is called. Check
    /// <see cref="EvaluationState"/> to tell no findings from not looking.
    /// </returns>
    /// <seealso cref="GuardrailContentSafetyCloudAdapter"/>
    public async Task<IReadOnlyList<GuardrailFinding>> EvaluateAsync(string text, string stage = "input", CancellationToken ct = default)
    {
        if (_airGappedMode || _remoteEvaluator is null)
            return [];
        return await _remoteEvaluator(text ?? "", stage, ct).ConfigureAwait(false);
    }
}
