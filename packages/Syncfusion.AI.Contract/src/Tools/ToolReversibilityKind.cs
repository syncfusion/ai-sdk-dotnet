using System.Text.Json.Serialization;

namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// Tells the runtime whether a tool's effect can be undone.
    /// </summary>
    /// <seealso cref="ToolDeclaration"/>
    /// <seealso cref="ApprovalEvent"/>
    /// <seealso cref="ApprovalRequest"/>
    public enum ToolReversibilityKind
    {
        /// <summary>
        /// The effect can be undone by calling a compensating tool.
        /// </summary>
        /// <seealso cref="ToolReversibilityKind"/>
        /// <seealso cref="ToolDeclaration"/>
        /// <seealso cref="ApprovalEvent"/>
        [JsonStringEnumMemberName("compensatable")]
        Compensatable,
        /// <summary>
        /// The effect leaves the system and cannot be undone, such as sending an email.
        /// </summary>
        /// <seealso cref="ToolReversibilityKind"/>
        /// <seealso cref="ToolDeclaration"/>
        /// <seealso cref="ApprovalEvent"/>
        [JsonStringEnumMemberName("irreversible-external")]
        IrreversibleExternal,
    }
}
