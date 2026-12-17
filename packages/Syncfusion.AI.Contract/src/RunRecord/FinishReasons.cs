namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// Converts provider finish reason text to <see cref="FinishReason"/>.
    /// </summary>
    /// <seealso cref="RunSpan"/>
    public static class FinishReasons
    {
        /// <summary>
        /// Parses a normalized finish reason such as <c>tool_calls</c>. A null, empty or unknown
        /// value gives <see cref="FinishReason.Other"/>.
        /// </summary>
        /// <param name="value">
        /// The text.
        /// </param>
        /// <returns>
        /// The matching value.
        /// </returns>
        /// <seealso cref="FinishReasons"/>
        /// <seealso cref="FinishReason"/>
        public static FinishReason Parse(string? value) => value?.Trim().ToLowerInvariant() switch
        {
            "stop" => FinishReason.Stop,
            "length" => FinishReason.Length,
            "tool_calls" => FinishReason.ToolCalls,
            "content_filter" => FinishReason.ContentFilter,
            "error" => FinishReason.Error,
            _ => FinishReason.Other,
        };

        /// <summary>
        /// The wire name of a value, such as <c>tool_calls</c>.
        /// </summary>
        /// <param name="reason">
        /// The value.
        /// </param>
        /// <returns>
        /// The name.
        /// </returns>
        /// <seealso cref="FinishReasons"/>
        /// <seealso cref="FinishReason"/>
        public static string ToWire(FinishReason reason) => reason switch
        {
            FinishReason.Stop => "stop",
            FinishReason.Length => "length",
            FinishReason.ToolCalls => "tool_calls",
            FinishReason.ContentFilter => "content_filter",
            FinishReason.Error => "error",
            _ => "other",
        };
    }
}
