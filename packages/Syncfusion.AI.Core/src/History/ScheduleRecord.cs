
namespace Syncfusion.AI.Core;

/// <summary>
/// A run scheduled to start at a later time.
/// </summary>
/// <param name="Id">
/// Schedule identifier.
/// </param>
/// <param name="DueAt">
/// When the run is due, as an RFC 3339 UTC timestamp.
/// </param>
/// <param name="InputsJson">
/// The run inputs as JSON.
/// </param>
/// <param name="Scope">
/// Scope such as tenant or workspace, or <c>null</c>.
/// </param>
/// <seealso cref="IAgentOpsStore"/>
internal sealed record ScheduleRecord(string Id, string DueAt, string InputsJson, string? Scope);
