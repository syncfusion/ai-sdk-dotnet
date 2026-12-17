using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// What <see cref="ContextEngine.ResolveForRunAsync(ContextResolutionRequest, CancellationToken)"/>
/// builds the context for.
/// </summary>
/// <example>
/// <code>
/// var request = new ContextResolutionRequest { UserPrompt = "filter orders", EntityId = "order-7"
/// };
/// </code>
/// </example>
/// <seealso cref="ContextEngine"/>
public sealed class ContextResolutionRequest
{
    /// <summary>
    /// The user's request, used to rank items.
    /// </summary>
    /// <seealso cref="ContextResolutionRequest"/>
    public required string UserPrompt { get; init; }

    /// <summary>
    /// Earlier messages, or <c>null</c>.
    /// </summary>
    /// <seealso cref="ContextResolutionRequest"/>
    public IReadOnlyList<RunMessage>? ConversationHistory { get; init; }

    /// <summary>
    /// Items that must be included, or <c>null</c>.
    /// </summary>
    /// <seealso cref="ContextResolutionRequest"/>
    public IReadOnlyList<string>? PinnedItemIds { get; init; }

    /// <summary>
    /// Token budget for this run, or <c>null</c> to use the default.
    /// </summary>
    /// <seealso cref="ContextResolutionRequest"/>
    public int? TokenBudgetOverride { get; init; }

    /// <summary>
    /// An entity whose facts should be added, or <c>null</c>.
    /// </summary>
    /// <seealso cref="ContextResolutionRequest"/>
    public string? EntityId { get; init; }

    /// <summary>
    /// The user making the request, or <c>null</c> to use the current ambient identity.
    /// </summary>
    /// <seealso cref="ContextResolutionRequest"/>
    public TenantIdentityContext? TenantIdentity { get; init; }

    /// <summary>
    /// The tools for the run, or <c>null</c> to use the tools of registered controls.
    /// </summary>
    /// <seealso cref="ContextResolutionRequest"/>
    public IReadOnlyList<ToolDeclaration>? DeclaredTools { get; init; }
}
