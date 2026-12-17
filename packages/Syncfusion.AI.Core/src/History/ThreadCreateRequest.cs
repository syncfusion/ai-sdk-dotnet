using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// A request to create a conversation thread.
/// </summary>
/// <param name="TenantId">
/// Tenant identifier.
/// </param>
/// <param name="UserId">
/// User identifier.
/// </param>
/// <param name="Title">
/// Thread title.
/// </param>
/// <param name="Id">
/// An identifier to use, or <c>null</c> to generate one. Defaults to <c>null</c>.
/// </param>
/// <param name="InitialMessages">
/// Messages to start with, or <c>null</c>. Defaults to <c>null</c>.
/// </param>
/// <param name="ParentThreadId">
/// Thread this one was branched from, or <c>null</c>. Defaults to <c>null</c>.
/// </param>
/// <param name="ForkedAtTurnIndex">
/// Turn at which the branch was made, or <c>null</c>. Defaults to <c>null</c>.
/// </param>
/// <seealso cref="IThreadStore.CreateThreadAsync"/>
internal sealed record ThreadCreateRequest(
    string TenantId,
    string UserId,
    string Title,
    string? Id = null,
    IReadOnlyList<RunMessage>? InitialMessages = null,
    string? ParentThreadId = null,
    int? ForkedAtTurnIndex = null);
