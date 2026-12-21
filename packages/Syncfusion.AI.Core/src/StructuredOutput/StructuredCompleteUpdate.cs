using System.Text;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The last update of a successful run: the answer passed the same check as tool arguments.
/// </summary>
/// <typeparam name="T">
/// The type the answer is read into.
/// </typeparam>
/// <param name="Value">
/// The validated answer.
/// </param>
/// <seealso cref="StructuredUpdate"/>
public sealed record StructuredCompleteUpdate<T>(T Value) : StructuredUpdate;
