using System.Text.Json.Serialization;

namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// The kind of problem a guardrail found. The names match the <c>category</c> values of
    /// <c>run.schema.json</c>.
    /// </summary>
    /// <seealso cref="GuardrailFinding"/>
    public enum GuardrailCategoryKind
    {
        /// <summary>
        /// Personal data such as an email address or a card number.
        /// </summary>
        /// <seealso cref="GuardrailCategoryKind"/>
        /// <seealso cref="GuardrailFinding"/>
        [JsonStringEnumMemberName("PII")] PII,
        /// <summary>
        /// A secret such as an API key or a password.
        /// </summary>
        /// <seealso cref="GuardrailCategoryKind"/>
        /// <seealso cref="GuardrailFinding"/>
        [JsonStringEnumMemberName("Secret")] Secret,
        /// <summary>
        /// An attempt to override the instructions, written by the user.
        /// </summary>
        /// <seealso cref="GuardrailCategoryKind"/>
        /// <seealso cref="GuardrailFinding"/>
        [JsonStringEnumMemberName("PromptInjection")] PromptInjection,
        /// <summary>
        /// An attempt to override the instructions, hidden in retrieved or tool content.
        /// </summary>
        /// <seealso cref="GuardrailCategoryKind"/>
        /// <seealso cref="GuardrailFinding"/>
        [JsonStringEnumMemberName("IndirectInjection")] IndirectInjection,
        /// <summary>
        /// Markdown that would send data to another site, such as a remote image link.
        /// </summary>
        /// <seealso cref="GuardrailCategoryKind"/>
        /// <seealso cref="GuardrailFinding"/>
        [JsonStringEnumMemberName("MarkdownExfil")] MarkdownExfil,
        /// <summary>
        /// Content that does not match the shape that was expected.
        /// </summary>
        /// <seealso cref="GuardrailCategoryKind"/>
        /// <seealso cref="GuardrailFinding"/>
        [JsonStringEnumMemberName("SchemaInvalid")] SchemaInvalid,
    }
}
