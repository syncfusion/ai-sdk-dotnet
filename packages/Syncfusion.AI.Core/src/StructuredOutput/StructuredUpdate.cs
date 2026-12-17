using System.Text;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// One update of a structured streaming run. Only <see cref="StructuredCompleteUpdate{T}"/> has
/// passed validation; partial and element values are untrusted.
/// </summary>
/// <seealso cref="SfRunner"/>
/// <seealso cref="StructuredPartialUpdate"/>
/// <seealso cref="StructuredElementUpdate"/>
public abstract record StructuredUpdate
{
    private protected StructuredUpdate() { }
}
