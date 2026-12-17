namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// A fact about a business entity, with where it came from and how reliable it is.
    /// </summary>
    /// <param name="FactId">
    /// Fact identifier.
    /// </param>
    /// <param name="TenantId">
    /// Tenant identifier.
    /// </param>
    /// <param name="EntityId">
    /// The entity the fact is about.
    /// </param>
    /// <param name="FactKey">
    /// Name of the fact, such as <c>billing.plan</c>.
    /// </param>
    /// <param name="FactValue">
    /// Value of the fact.
    /// </param>
    /// <param name="Reasoning">
    /// Why the fact is believed.
    /// </param>
    /// <param name="Confidence">
    /// How sure the system is.
    /// </param>
    /// <param name="AuthorityRank">
    /// How much to trust the source. Higher values win a conflict.
    /// </param>
    /// <param name="SourceAnchors">
    /// Where in the source documents the fact was found.
    /// </param>
    /// <param name="ObservedAtUtc">
    /// When the fact was observed, in UTC.
    /// </param>
    /// <param name="Status">
    /// The lifecycle state. Defaults to <see cref="MemoryLifecycleState.Active"/>.
    /// </param>
    /// <param name="SupersedesFactId">
    /// The fact this one replaces, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="HasUnresolvedConflict">
    /// <c>true</c> when sources disagree and no winner is chosen. Defaults to <c>false</c>.
    /// </param>
    /// <param name="RequiredRoleOrClaim">
    /// Role or claim a caller needs to read the fact, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <seealso cref="IMemoryEntityFactStore"/>
    public sealed record MemoryEntityFactRecord(
        string FactId,
        string TenantId,
        string EntityId,
        string FactKey,
        string FactValue,
        string Reasoning,
        double Confidence,
        int AuthorityRank,
        IReadOnlyList<CitationSource> SourceAnchors,
        DateTimeOffset ObservedAtUtc,
        MemoryLifecycleState Status = MemoryLifecycleState.Active,
        string? SupersedesFactId = null,
        bool HasUnresolvedConflict = false,
        string? RequiredRoleOrClaim = null);
}
