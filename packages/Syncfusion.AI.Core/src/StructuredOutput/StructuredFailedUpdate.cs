using System.Text;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The last update of a run that did not produce a valid answer.
/// </summary>
/// <param name="Violations">
/// What the answer got wrong. Empty when the run stopped for another reason.
/// </param>
/// <param name="RunFailureKind">
/// Why the run stopped when it is not a schema violation, such as <c>cancelled</c>, or <c>null</c>.
/// </param>
/// <seealso cref="StructuredUpdate"/>
public sealed record StructuredFailedUpdate(IReadOnlyList<string> Violations, string? RunFailureKind = null) : StructuredUpdate;
