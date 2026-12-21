using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// What <see cref="SfRunner"/> does with an unsupported schema keyword when a tool or output schema
/// is registered.
/// </summary>
/// <seealso cref="SfRunner"/>
internal enum ToolSchemaKeywordMode
{
    /// <summary>
    /// Throw <c>tool.schema_unsupported_keyword</c>.
    /// </summary>
    /// <seealso cref="ToolSchemaKeywordMode"/>
    /// <seealso cref="SfRunner"/>
    Reject,
    /// <summary>
    /// Register the schema and ignore the keyword. A rejected pattern is still an error.
    /// </summary>
    /// <seealso cref="ToolSchemaKeywordMode"/>
    /// <seealso cref="SfRunner"/>
    Warn,
}
