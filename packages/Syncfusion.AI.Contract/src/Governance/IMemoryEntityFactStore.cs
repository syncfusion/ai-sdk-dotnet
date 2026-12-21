namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// Stores facts about business entities and returns the ones a caller may see.
    /// </summary>
    /// <seealso cref="MemoryEntityFactRecord"/>
    public interface IMemoryEntityFactStore
    {
        /// <summary>
        /// Adds or updates an entity fact.
        /// </summary>
        /// <param name="fact">
        /// The fact to store.
        /// </param>
        /// <param name="ct">
        /// Cancels the operation.
        /// </param>
        /// <seealso cref="IMemoryEntityFactStore"/>
        /// <seealso cref="MemoryEntityFactRecord"/>
        Task UpsertEntityFactAsync(MemoryEntityFactRecord fact, CancellationToken ct = default);
        /// <summary>
        /// Gets the active facts of an entity that the caller is allowed to see.
        /// </summary>
        /// <param name="tenantId">
        /// Tenant identifier.
        /// </param>
        /// <param name="entityId">
        /// The entity.
        /// </param>
        /// <param name="callerIdentity">
        /// The caller, used to check roles and claims.
        /// </param>
        /// <param name="ct">
        /// Cancels the operation.
        /// </param>
        /// <returns>
        /// The visible active facts.
        /// </returns>
        /// <seealso cref="IMemoryEntityFactStore"/>
        /// <seealso cref="MemoryEntityFactRecord"/>
        /// <seealso cref="TenantIdentityContext"/>
        Task<IReadOnlyList<MemoryEntityFactRecord>> GetActiveEntityFactsAsync(
            string tenantId,
            string entityId,
            TenantIdentityContext callerIdentity,
            CancellationToken ct = default);
        /// <summary>
        /// Deletes the facts that came from a source document.
        /// </summary>
        /// <param name="tenantId">
        /// Tenant identifier.
        /// </param>
        /// <param name="sourceDocumentId">
        /// The source document.
        /// </param>
        /// <param name="ct">
        /// Cancels the operation.
        /// </param>
        /// <returns>
        /// The number of facts deleted.
        /// </returns>
        /// <seealso cref="IMemoryEntityFactStore"/>
        Task<int> PurgeFactsBySourceIdAsync(
            string tenantId,
            string sourceDocumentId,
            CancellationToken ct = default);
    }
}
