using System.Text;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// One finished item of a named array property of the answer.
/// </summary>
/// <param name="Attempt">
/// 1 for the first answer, 2 for the repair turn.
/// </param>
/// <param name="AfterChunk">
/// How many text pieces of this attempt had arrived.
/// </param>
/// <param name="Path">
/// The JSON pointer of the array property, such as <c>/invoices</c>.
/// </param>
/// <param name="Index">
/// The position of the item in the array.
/// </param>
/// <param name="Value">
/// The item. It is untrusted until the complete update.
/// </param>
/// <seealso cref="StructuredPartialJson"/>
/// <seealso cref="StructuredUpdate"/>
public sealed record StructuredElementUpdate(int Attempt, int AfterChunk, string Path, int Index, StructuredPartialJson Value) : StructuredUpdate;
