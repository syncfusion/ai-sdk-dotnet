using System.Text.Json.Serialization;

namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// The kind of runtime that produced a <see cref="RunRecord"/>.
    /// </summary>
    /// <remarks>
    /// <see cref="Default"/> is the SDK's own runner. The other values identify adapters
    /// that wrap an external agent framework and emit the same run record.
    /// </remarks>
    /// <seealso cref="RunnerIdentity"/>
    public enum RunnerKind
    {
        /// <summary>
        /// Microsoft Agent Framework adapter.
        /// </summary>
        /// <seealso cref="RunnerKind"/>
        /// <seealso cref="RunnerIdentity"/>
        [JsonStringEnumMemberName("maf-adapter")]
        MafAdapter,
        /// <summary>
        /// The built-in Syncfusion runner.
        /// </summary>
        /// <seealso cref="RunnerKind"/>
        /// <seealso cref="RunnerIdentity"/>
        [JsonStringEnumMemberName("syncfusion-runner")]
        [System.Text.Json.Serialization.JsonPropertyName("syncfusion-runner")]
        Default,
        /// <summary>
        /// AG-UI protocol adapter.
        /// </summary>
        /// <seealso cref="RunnerKind"/>
        /// <seealso cref="RunnerIdentity"/>
        [JsonStringEnumMemberName("ag-ui-adapter")]
        AgUiAdapter,
        /// <summary>
        /// Semantic Kernel adapter.
        /// </summary>
        /// <seealso cref="RunnerKind"/>
        /// <seealso cref="RunnerIdentity"/>
        [JsonStringEnumMemberName("semantic-kernel-adapter")]
        SemanticKernelAdapter,
        /// <summary>
        /// AutoGen adapter.
        /// </summary>
        /// <seealso cref="RunnerKind"/>
        /// <seealso cref="RunnerIdentity"/>
        [JsonStringEnumMemberName("autogen-adapter")]
        AutoGenAdapter,
        /// <summary>
        /// LangGraph adapter.
        /// </summary>
        /// <seealso cref="RunnerKind"/>
        /// <seealso cref="RunnerIdentity"/>
        [JsonStringEnumMemberName("langgraph-adapter")]
        LangGraphAdapter,
        /// <summary>
        /// LlamaIndex adapter.
        /// </summary>
        /// <seealso cref="RunnerKind"/>
        /// <seealso cref="RunnerIdentity"/>
        [JsonStringEnumMemberName("llamaindex-adapter")]
        LlamaIndexAdapter,
        /// <summary>
        /// Mastra adapter.
        /// </summary>
        /// <seealso cref="RunnerKind"/>
        /// <seealso cref="RunnerIdentity"/>
        [JsonStringEnumMemberName("mastra-adapter")]
        MastraAdapter,
    }
}
