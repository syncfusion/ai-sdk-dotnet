namespace Syncfusion.AI.Governance
{

    /// <summary>
    /// A custom pattern that guardrails treat as personal data.
    /// </summary>
    /// <param name="Name">
    /// Pattern name.
    /// </param>
    /// <param name="Pattern">
    /// Regular expression that matches the data.
    /// </param>
    /// <param name="Token">
    /// Replacement text, such as <c>[EMPLOYEE_ID]</c>.
    /// </param>
    /// <param name="IsReversible">
    /// <c>true</c> when the original value can be restored in the answer.
    /// </param>
    /// <seealso cref="GuardrailOptions"/>
    public sealed record GuardrailCustomPiiDescriptor(string Name, string Pattern, string Token, bool IsReversible = true);
}
