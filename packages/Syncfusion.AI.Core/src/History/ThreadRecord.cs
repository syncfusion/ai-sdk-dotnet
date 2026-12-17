using System.Text.Json.Serialization;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// A saved conversation: its messages and the runs that produced them.
/// </summary>
/// <param name="Id">
/// Thread identifier.
/// </param>
/// <param name="TenantId">
/// Tenant identifier.
/// </param>
/// <param name="UserId">
/// User identifier.
/// </param>
/// <param name="Title">
/// Thread title.
/// </param>
/// <param name="CreatedAtUtc">
/// When the thread was created, in UTC.
/// </param>
/// <param name="UpdatedAtUtc">
/// When the thread last changed, in UTC.
/// </param>
/// <param name="ParentThreadId">
/// Thread this one was branched from, or <c>null</c>. Defaults to <c>null</c>.
/// </param>
/// <param name="ForkedAtTurnIndex">
/// Turn at which the branch was made, or <c>null</c>. Defaults to <c>null</c>.
/// </param>
/// <param name="Messages">
/// The conversation messages, or <c>null</c>. Defaults to <c>null</c>.
/// </param>
/// <param name="RunIds">
/// Identifiers of the runs in the thread, or <c>null</c>. Defaults to <c>null</c>.
/// </param>
/// <param name="Runs">
/// The runs in the thread, or <c>null</c>. Defaults to <c>null</c>.
/// </param>
/// <seealso cref="IThreadStore"/>
internal sealed record ThreadRecord(
    string Id,
    string TenantId,
    string UserId,
    string Title,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc,
    string? ParentThreadId = null,
    int? ForkedAtTurnIndex = null,
    [property: JsonConverter(typeof(JsonValueListConverter<RunMessage>))] IReadOnlyList<RunMessage>? Messages = null,
    [property: JsonConverter(typeof(JsonValueListConverter<string>))] IReadOnlyList<string>? RunIds = null,
    [property: JsonConverter(typeof(JsonValueListConverter<RunRecord>))] IReadOnlyList<RunRecord>? Runs = null);
