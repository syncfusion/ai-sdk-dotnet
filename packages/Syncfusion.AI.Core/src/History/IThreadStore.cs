using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// Stores conversation threads, with search, branching and deletion.
/// </summary>
/// <seealso cref="ThreadRecord"/>
/// <seealso cref="TenantScope"/>
internal interface IThreadStore
{
    /// <summary>
    /// Creates a thread.
    /// </summary>
    /// <param name="request">
    /// The thread to create.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// The created thread.
    /// </returns>
    Task<ThreadRecord> CreateThreadAsync(ThreadCreateRequest request, CancellationToken ct = default);
    /// <summary>
    /// Gets a thread, limited to a tenant and user.
    /// </summary>
    /// <param name="threadId">
    /// Thread identifier.
    /// </param>
    /// <param name="scope">
    /// Tenant and user the thread must belong to, or <c>null</c> for no limit. Defaults to
    /// <c>null</c>.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// The thread, or <c>null</c> if it does not exist or is out of scope.
    /// </returns>
    Task<ThreadRecord?> GetThreadAsync(string threadId, TenantScope? scope = null, CancellationToken ct = default);
    /// <summary>
    /// Gets a thread of a tenant.
    /// </summary>
    /// <param name="tenantId">
    /// Tenant identifier.
    /// </param>
    /// <param name="threadId">
    /// Thread identifier.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// The thread, or <c>null</c> if it does not exist.
    /// </returns>
    Task<ThreadRecord?> GetThreadAsync(string tenantId, string threadId, CancellationToken ct = default);
    /// <summary>
    /// Gets a thread for a signed-in user.
    /// </summary>
    /// <param name="threadId">
    /// Thread identifier.
    /// </param>
    /// <param name="identity">
    /// The user, or <c>null</c> for no limit.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// The thread, or <c>null</c> if it does not exist or is out of scope.
    /// </returns>
    Task<ThreadRecord?> GetThreadAsync(string threadId, TenantIdentityContext? identity, CancellationToken ct = default) =>
        GetThreadAsync(threadId, identity is null ? null : new TenantScope(identity.TenantId, identity.UserId), ct);
    /// <summary>
    /// Adds messages to the end of a thread.
    /// </summary>
    /// <param name="threadId">
    /// Thread identifier.
    /// </param>
    /// <param name="messages">
    /// The messages to add.
    /// </param>
    /// <param name="runId">
    /// The run that produced them, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="scope">
    /// Tenant and user the thread must belong to, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// The updated thread.
    /// </returns>
    Task<ThreadRecord> AppendThreadTurnAsync(string threadId, IEnumerable<RunMessage> messages, string? runId = null, TenantScope? scope = null, CancellationToken ct = default);
    /// <summary>
    /// Deletes all threads of a user.
    /// </summary>
    /// <param name="scope">
    /// Tenant and user whose threads are deleted.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// The number of threads deleted.
    /// </returns>
    Task<int> DeleteUserThreadsAsync(TenantScope scope, CancellationToken ct = default);
    /// <summary>
    /// Deletes all threads of a signed-in user.
    /// </summary>
    /// <param name="scope">
    /// The user whose threads are deleted.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// The number of threads deleted.
    /// </returns>
    Task<int> DeleteUserThreadsAsync(TenantIdentityContext scope, CancellationToken ct = default) =>
        DeleteUserThreadsAsync(new TenantScope(scope.TenantId, scope.UserId), ct);
    /// <summary>
    /// Deletes all threads of a user.
    /// </summary>
    /// <param name="tenantId">
    /// Tenant identifier.
    /// </param>
    /// <param name="userId">
    /// User identifier.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// The number of threads deleted.
    /// </returns>
    Task<int> DeleteUserThreadsAsync(string tenantId, string userId, CancellationToken ct = default);
    /// <summary>
    /// Deletes one thread of a user with its runs and run events. Forks of it and the user's other
    /// runs stay.
    /// </summary>
    /// <param name="threadId">
    /// The thread to delete.
    /// </param>
    /// <param name="scope">
    /// Tenant and user that own the thread. Both are required.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// <c>true</c> when the thread was deleted. <c>false</c> when it does not exist, belongs to
    /// another user or tenant; nothing is deleted then.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The tenant or the user is missing.
    /// </exception>
    Task<bool> DeleteThreadAsync(string threadId, TenantScope scope, CancellationToken ct = default);
    /// <summary>
    /// Deletes threads that have passed their retention period.
    /// </summary>
    /// <param name="nowUtc">
    /// The current time, in UTC.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// The number of threads deleted.
    /// </returns>
    Task<int> PruneExpiredAsync(DateTimeOffset nowUtc, CancellationToken ct = default);
}
