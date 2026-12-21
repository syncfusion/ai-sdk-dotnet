using System.Text.Json.Serialization;

namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// The type of work recorded by a <see cref="RunSpan"/>.
    /// </summary>
    /// <seealso cref="RunSpan"/>
    public enum RunSpanKind
    {
        /// <summary>
        /// A model call.
        /// </summary>
        /// <seealso cref="RunSpanKind"/>
        /// <seealso cref="RunSpan"/>
        Model,
        /// <summary>
        /// A tool call.
        /// </summary>
        /// <seealso cref="RunSpanKind"/>
        /// <seealso cref="RunSpan"/>
        Tool,
        /// <summary>
        /// A wait for a person to approve a call.
        /// </summary>
        /// <seealso cref="RunSpanKind"/>
        /// <seealso cref="RunSpan"/>
        Approval,
        /// <summary>
        /// A response served from the cache.
        /// </summary>
        /// <seealso cref="RunSpanKind"/>
        /// <seealso cref="RunSpan"/>
        [JsonStringEnumMemberName("cache-hit")]
        CacheHit,
        /// <summary>
        /// A cache lookup that found nothing.
        /// </summary>
        /// <seealso cref="RunSpanKind"/>
        /// <seealso cref="RunSpan"/>
        [JsonStringEnumMemberName("cache-miss")]
        CacheMiss,
        /// <summary>
        /// Code ran in a sandbox.
        /// </summary>
        /// <seealso cref="RunSpanKind"/>
        /// <seealso cref="RunSpan"/>
        Sandbox,
        /// <summary>
        /// A skill was loaded or run.
        /// </summary>
        /// <seealso cref="RunSpanKind"/>
        /// <seealso cref="RunSpan"/>
        Skill,
        /// <summary>
        /// A guardrail check.
        /// </summary>
        /// <seealso cref="RunSpanKind"/>
        /// <seealso cref="RunSpan"/>
        Guardrail,
        /// <summary>
        /// Context was built, trimmed or masked.
        /// </summary>
        /// <seealso cref="RunSpanKind"/>
        /// <seealso cref="RunSpan"/>
        Context,
        /// <summary>
        /// A model-routing decision.
        /// </summary>
        /// <seealso cref="RunSpanKind"/>
        /// <seealso cref="RunSpan"/>
        Router,
        /// <summary>
        /// A delegated sub-agent run.
        /// </summary>
        /// <seealso cref="RunSpanKind"/>
        /// <seealso cref="RunSpan"/>
        Subagent,
        /// <summary>
        /// A verification step on an answer.
        /// </summary>
        /// <seealso cref="RunSpanKind"/>
        /// <seealso cref="RunSpan"/>
        Verification,
    }
}
