using System.Text.Json.Serialization;

namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// The closed set of normalized finish reasons. The wire names use underscores:
    /// <c>tool_calls</c>, <c>content_filter</c>.
    /// </summary>
    /// <seealso cref="ModelTurn"/>
    /// <seealso cref="FinishReasons"/>
    /// <seealso cref="RunSpan"/>
    public enum FinishReason
    {
        /// <summary>
        /// The model finished its answer.
        /// </summary>
        /// <seealso cref="FinishReason"/>
        /// <seealso cref="ModelTurn"/>
        /// <seealso cref="FinishReasons"/>
        [JsonStringEnumMemberName("stop")]
        Stop,
        /// <summary>
        /// The output limit was reached.
        /// </summary>
        /// <seealso cref="FinishReason"/>
        /// <seealso cref="ModelTurn"/>
        /// <seealso cref="FinishReasons"/>
        [JsonStringEnumMemberName("length")]
        Length,
        /// <summary>
        /// The model asked to run tools.
        /// </summary>
        /// <seealso cref="FinishReason"/>
        /// <seealso cref="ModelTurn"/>
        /// <seealso cref="FinishReasons"/>
        [JsonStringEnumMemberName("tool_calls")]
        ToolCalls,
        /// <summary>
        /// A content filter or refusal ended the answer.
        /// </summary>
        /// <seealso cref="FinishReason"/>
        /// <seealso cref="ModelTurn"/>
        /// <seealso cref="FinishReasons"/>
        [JsonStringEnumMemberName("content_filter")]
        ContentFilter,
        /// <summary>
        /// The model call failed or the provider reported an error.
        /// </summary>
        /// <seealso cref="FinishReason"/>
        /// <seealso cref="ModelTurn"/>
        /// <seealso cref="FinishReasons"/>
        [JsonStringEnumMemberName("error")]
        Error,
        /// <summary>
        /// Any other reason.
        /// </summary>
        /// <seealso cref="FinishReason"/>
        /// <seealso cref="ModelTurn"/>
        /// <seealso cref="FinishReasons"/>
        [JsonStringEnumMemberName("other")]
        Other,
    }
}
