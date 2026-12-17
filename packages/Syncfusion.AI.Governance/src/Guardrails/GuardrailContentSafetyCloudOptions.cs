using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Governance;

/// <summary>
/// Settings for <see cref="GuardrailContentSafetyCloudAdapter"/>.
/// </summary>
/// <seealso cref="GuardrailContentSafetyCloudAdapter"/>
public sealed class GuardrailContentSafetyCloudOptions
{
    /// <summary>
    /// Whether the adapter never calls a cloud service. Defaults to <c>true</c>.
    /// </summary>
    /// <seealso cref="GuardrailContentSafetyCloudOptions"/>
    public bool IsAirGapped { get; init; } = true;

    /// <summary>
    /// Calls the cloud service with a text and the stage, or <c>null</c>.
    /// </summary>
    /// <seealso cref="GuardrailContentSafetyCloudOptions"/>
    public Func<string, string, CancellationToken, Task<IReadOnlyList<GuardrailFinding>>>? RemoteEvaluator { get; init; }
}
