using System.Security.Cryptography;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Governance;

/// <summary>
/// Settings for the guardrails pipeline.
/// </summary>
/// <seealso cref="SfGuardrails"/>
public sealed class GuardrailOptions
{
    /// <summary>
    /// Gets or sets whether personal data is masked on the device. The default is <c>true</c>.
    /// </summary>
    /// <seealso cref="GuardrailOptions"/>
    [System.Text.Json.Serialization.JsonPropertyName("enableLocalPiiMasking")]
    public bool IsLocalPiiMaskingEnabled { get; set; } = true;
    /// <summary>
    /// Gets or sets whether untrusted data is checked for hidden instructions. The default is
    /// <c>true</c>.
    /// </summary>
    /// <seealso cref="GuardrailOptions"/>
    [System.Text.Json.Serialization.JsonPropertyName("enableIndirectInjectionShield")]
    public bool IsIndirectInjectionShieldEnabled { get; set; } = true;
    /// <summary>
    /// Gets or sets whether runs are cleaned of sensitive data before they are stored. The default
    /// is <c>true</c>.
    /// </summary>
    /// <seealso cref="GuardrailOptions"/>
    [System.Text.Json.Serialization.JsonPropertyName("enableTraceStoreRedaction")]
    public bool IsTraceStoreRedactionEnabled { get; set; } = true;
    /// <summary>
    /// Gets or sets whether masked values are replaced with tokens that can be turned back into the
    /// original. The default is <c>false</c>.
    /// </summary>
    /// <seealso cref="GuardrailOptions"/>
    [System.Text.Json.Serialization.JsonPropertyName("enableReversiblePseudonymization")]
    public bool IsReversiblePseudonymizationEnabled { get; set; }
    /// <summary>
    /// Gets or sets whether the local classifier is used. The default is <c>false</c>.
    /// </summary>
    /// <seealso cref="GuardrailOptions"/>
    public bool IsLocalClassifierEnabled { get; set; }
    /// <summary>
    /// Gets or sets what happens when an injection is detected. The default is
    /// <c>GuardrailActionKind.RequireApprovalOnTools</c>.
    /// </summary>
    /// <seealso cref="GuardrailOptions"/>
    [System.Text.Json.Serialization.JsonPropertyName("onInjectionDetected")]
    public GuardrailActionKind InjectionAction { get; set; } = GuardrailActionKind.RequireApprovalOnTools;
    /// <summary>
    /// The finding categories that force the turn onto a local model. Empty by default
    /// (the host opts in).
    /// </summary>
    /// <seealso cref="GuardrailOptions"/>
    [System.Text.Json.Serialization.JsonPropertyName("routeToLocalOnCategories")]
    public ISet<GuardrailCategoryKind> LocalRoutingCategories { get; } = new HashSet<GuardrailCategoryKind>();
    /// <summary>
    /// Gets the UI components that generated UIs may use.
    /// </summary>
    /// <seealso cref="GuardrailOptions"/>
    public ISet<string> AllowedA2UiComponents { get; } = new HashSet<string>(StringComparer.Ordinal);
    /// <summary>
    /// Gets extra patterns that count as personal data.
    /// </summary>
    /// <seealso cref="GuardrailOptions"/>
    /// <seealso cref="GuardrailCustomPiiDescriptor"/>
    public IList<GuardrailCustomPiiDescriptor> CustomPatterns { get; init; } = new List<GuardrailCustomPiiDescriptor>();
    /// <summary>
    /// Gets or sets your own check of a text, called with the text and the stage, or <c>null</c>.
    /// </summary>
    /// <seealso cref="GuardrailOptions"/>
    public Func<string, string, IReadOnlyList<GuardrailFinding>>? CustomClassifier { get; set; }
    /// <summary>
    /// Gets or sets the on-device model for finding personal data, or <c>null</c>.
    /// </summary>
    /// <seealso cref="GuardrailOptions"/>
    /// <seealso cref="IGuardrailNerClassifier"/>
    public IGuardrailNerClassifier? OnnxClassifier { get; set; }
    /// <summary>
    /// Gets or sets an outside content safety service. Without a working evaluator it is reported
    /// as not evaluated.
    /// </summary>
    /// <seealso cref="GuardrailOptions"/>
    /// <seealso cref="IGuardrailContentSafetyFilter"/>
    public IGuardrailContentSafetyFilter? ContentSafetyFilter { get; set; }
    /// <summary>
    /// Gets or sets whether the run ends (<c>policy_blocked</c>, code
    /// <c>guardrail.not_evaluated</c>) when a safety stage did not evaluate. The default is
    /// <c>true</c>; set <c>false</c> to continue without the check.
    /// </summary>
    /// <seealso cref="GuardrailOptions"/>
    [System.Text.Json.Serialization.JsonPropertyName("failOnNotEvaluated")]
    public bool ShouldFailOnNotEvaluated { get; set; } = true;
    /// <summary>
    /// Gets or sets the function that creates the random marker that wraps untrusted data.
    /// </summary>
    /// <seealso cref="GuardrailOptions"/>
    public Func<string> NonceFactory { get; set; } = () => Convert.ToHexString(RandomNumberGenerator.GetBytes(4)).ToLowerInvariant();
}
