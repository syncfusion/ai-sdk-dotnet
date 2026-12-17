using System.Text;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The answer so far: the object with open structures closed, and which paths are complete.
/// </summary>
/// <param name="Attempt">
/// 1 for the first answer, 2 for the repair turn. The snapshots of the repair turn restart from
/// empty.
/// </param>
/// <param name="AfterChunk">
/// How many text pieces of this attempt had arrived.
/// </param>
/// <param name="Value">
/// The snapshot. It is untrusted.
/// </param>
/// <seealso cref="StructuredPartialJson"/>
/// <seealso cref="StructuredUpdate"/>
public sealed record StructuredPartialUpdate(int Attempt, int AfterChunk, StructuredPartialJson Value) : StructuredUpdate;
