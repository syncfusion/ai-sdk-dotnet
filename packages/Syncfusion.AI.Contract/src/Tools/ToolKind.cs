using System.Text.Json.Serialization;

namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// Classifies what a tool does, so the runtime can apply the right policy.
    /// </summary>
    /// <seealso cref="ToolDeclaration"/>
    public enum ToolKind
    {
        /// <summary>
        /// An ordinary tool.
        /// </summary>
        /// <seealso cref="ToolKind"/>
        /// <seealso cref="ToolDeclaration"/>
        General,
        /// <summary>
        /// A tool that retrieves knowledge and may return citations.
        /// </summary>
        /// <seealso cref="ToolKind"/>
        /// <seealso cref="ToolDeclaration"/>
        [JsonStringEnumMemberName("knowledge-retrieval")]
        KnowledgeRetrieval,
        /// <summary>
        /// A tool that changes the state of a UI control and may need approval.
        /// </summary>
        /// <seealso cref="ToolKind"/>
        /// <seealso cref="ToolDeclaration"/>
        [JsonStringEnumMemberName("control-action")]
        ControlAction,
        /// <summary>
        /// A tool whose schema was supplied at runtime from outside the code, for example from an
        /// MCP server. Its input is always validated.
        /// </summary>
        /// <seealso cref="ToolKind"/>
        /// <seealso cref="ToolDeclaration"/>
        Dynamic,
    }
}
