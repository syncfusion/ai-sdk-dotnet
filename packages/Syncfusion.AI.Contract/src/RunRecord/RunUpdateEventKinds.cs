namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// The names of the events carried by a <see cref="RunUpdate"/>.
    /// </summary>
    /// <seealso cref="RunUpdate"/>
    public static class RunUpdateEventKinds
    {
        /// <summary>
        /// A run began.
        /// </summary>
        /// <seealso cref="RunUpdateEventKinds"/>
        public const string RunStarted = "run.started";
        /// <summary>
        /// A block of the model's reasoning began (opt-in).
        /// </summary>
        /// <seealso cref="RunUpdateEventKinds"/>
        public const string ReasoningStart = "reasoning.start";
        /// <summary>
        /// The model streamed more reasoning text (opt-in).
        /// </summary>
        /// <seealso cref="RunUpdateEventKinds"/>
        public const string ReasoningDelta = "reasoning.delta";
        /// <summary>
        /// A block of the model's reasoning ended (opt-in).
        /// </summary>
        /// <seealso cref="RunUpdateEventKinds"/>
        public const string ReasoningEnd = "reasoning.end";
        /// <summary>
        /// The model streamed more text.
        /// </summary>
        /// <seealso cref="RunUpdateEventKinds"/>
        public const string TextDelta = "text.delta";
        /// <summary>
        /// The model requested a tool call.
        /// </summary>
        /// <seealso cref="RunUpdateEventKinds"/>
        public const string ToolCall = "tool.call";
        /// <summary>
        /// A tool returned a result.
        /// </summary>
        /// <seealso cref="RunUpdateEventKinds"/>
        public const string ToolResult = "tool.result";
        /// <summary>
        /// A tool call needs approval.
        /// </summary>
        /// <seealso cref="RunUpdateEventKinds"/>
        public const string ApprovalRequested = "approval.requested";
        /// <summary>
        /// An approval was decided.
        /// </summary>
        /// <seealso cref="RunUpdateEventKinds"/>
        public const string ApprovalDecided = "approval.decided";
        /// <summary>
        /// A trace span was recorded.
        /// </summary>
        /// <seealso cref="RunUpdateEventKinds"/>
        public const string SpanRecorded = "span.recorded";
        /// <summary>
        /// The run paused to wait for input.
        /// </summary>
        /// <seealso cref="RunUpdateEventKinds"/>
        public const string RunPaused = "run.paused";
        /// <summary>
        /// The run finished.
        /// </summary>
        /// <seealso cref="RunUpdateEventKinds"/>
        public const string RunCompleted = "run.completed";
        /// <summary>
        /// The run failed.
        /// </summary>
        /// <seealso cref="RunUpdateEventKinds"/>
        public const string RunFailed = "run.failed";
        /// <summary>
        /// The run was cancelled.
        /// </summary>
        /// <seealso cref="RunUpdateEventKinds"/>
        public const string RunCancelled = "run.cancelled";
        /// <summary>
        /// A step began (opt-in, RG-11).
        /// </summary>
        /// <seealso cref="RunUpdateEventKinds"/>
        public const string StepStarted = "step.started";
        /// <summary>
        /// A step ended (opt-in, RG-11).
        /// </summary>
        /// <seealso cref="RunUpdateEventKinds"/>
        public const string StepFinished = "step.finished";
        /// <summary>
        /// The model started streaming the arguments of a tool call (opt-in, with step events).
        /// </summary>
        /// <seealso cref="RunUpdateEventKinds"/>
        public const string ToolInputStart = "tool.input.start";
        /// <summary>
        /// The model streamed a piece of the arguments of a tool call (opt-in, with step events).
        /// </summary>
        /// <seealso cref="RunUpdateEventKinds"/>
        public const string ToolInputDelta = "tool.input.delta";
        /// <summary>
        /// The arguments of a tool call are complete (opt-in, with step events).
        /// </summary>
        /// <seealso cref="RunUpdateEventKinds"/>
        public const string ToolInputEnd = "tool.input.end";

        /// <summary>
        /// Every event name, in the order they are declared.
        /// </summary>
        /// <seealso cref="RunUpdateEventKinds"/>
        /// <seealso cref="ToolCall"/>
        public static readonly IReadOnlyList<string> All =
        [
            RunStarted,
            ReasoningStart,
            ReasoningDelta,
            ReasoningEnd,
            TextDelta,
            ToolCall,
            ToolResult,
            ApprovalRequested,
            ApprovalDecided,
            SpanRecorded,
            RunPaused,
            RunCompleted,
            RunFailed,
            RunCancelled,
            StepStarted,
            StepFinished,
            ToolInputStart,
            ToolInputDelta,
            ToolInputEnd,
        ];
    }
}
