using System.Text.Json.Serialization;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core
{
    /// <summary>
    /// Collects context items and builds the context for each run within a token budget.
    /// </summary>
    /// <seealso cref="ContextItem"/>
    /// <seealso cref="ContextResolutionResult"/>
    public interface IContextEngine
    {
        /// <summary>
        /// Registers a context item.
        /// </summary>
        /// <param name="item">
        /// The item to register.
        /// </param>
        /// <returns>
        /// A handle. Dispose it to remove the item.
        /// </returns>
        /// <seealso cref="IContextEngine"/>
        /// <seealso cref="ContextItem"/>
        IDisposable RegisterItem(ContextItem item);

        /// <summary>
        /// Registers a UI control's state as a context item.
        /// </summary>
        /// <param name="control">
        /// The control to register.
        /// </param>
        /// <returns>
        /// A handle. Dispose it to remove the control.
        /// </returns>
        /// <seealso cref="IContextEngine"/>
        IDisposable RegisterControl(IControlToolProvider control) =>
            RegisterItem(new ContextItem(
                $"control:{control.ControlId}",
                ContextSourceKind.Control,
                control.ControlId,
                Value: null,
                ValueFactory: _ => new ValueTask<object?>(control.GetContextSnapshot())));

        /// <summary>
        /// Builds the context for a run.
        /// </summary>
        /// <param name="userPrompt">
        /// The user's request, used to rank items.
        /// </param>
        /// <param name="pinnedItemIds">
        /// Items that must be included, or <c>null</c>.
        /// </param>
        /// <param name="tokenBudgetOverride">
        /// Token budget for this run, or <c>null</c> for the default.
        /// </param>
        /// <param name="ct">
        /// Cancels the operation.
        /// </param>
        /// <returns>
        /// The resolved context and a report of what was included.
        /// </returns>
        /// <seealso cref="IContextEngine"/>
        /// <seealso cref="ContextResolutionResult"/>
        Task<ContextResolutionResult> ResolveForRunAsync(
            string userPrompt,
            IReadOnlyList<string>? pinnedItemIds = null,
            int? tokenBudgetOverride = null,
            CancellationToken ct = default);

        /// <summary>
        /// Builds the context for a run, including prior conversation history.
        /// </summary>
        /// <param name="userPrompt">
        /// The user's request. Items are ranked by how well they match it.
        /// </param>
        /// <param name="conversationHistory">
        /// Earlier messages of the conversation, or <c>null</c>.
        /// </param>
        /// <param name="pinnedItemIds">
        /// Items that must be included, or <c>null</c>.
        /// </param>
        /// <param name="tokenBudgetOverride">
        /// The token budget for this run, or <c>null</c> to use the default budget.
        /// </param>
        /// <param name="ct">
        /// Cancels collecting the context.
        /// </param>
        /// <seealso cref="IContextEngine"/>
        /// <seealso cref="ContextResolutionResult"/>
        Task<ContextResolutionResult> ResolveForRunAsync(
            string userPrompt,
            IReadOnlyList<RunMessage>? conversationHistory,
            IReadOnlyList<string>? pinnedItemIds = null,
            int? tokenBudgetOverride = null,
            CancellationToken ct = default) =>
            ResolveForRunAsync(userPrompt, pinnedItemIds, tokenBudgetOverride, ct);
    }
}
