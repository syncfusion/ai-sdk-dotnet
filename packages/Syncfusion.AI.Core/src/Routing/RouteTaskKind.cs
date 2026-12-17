using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Syncfusion.AI.Core
{
    /// <summary>
    /// The kind of work a request asks the model to do, used to pick a model.
    /// </summary>
    /// <remarks>
    /// Values: <c>Chat</c>, <c>Summarize</c>, <c>Rewrite</c>, <c>Autocomplete</c>,
    /// <c>StructuredExtract</c>,
    /// <c>ToolPlanning</c> and <c>CodeOrFormula</c>.
    /// </remarks>
    /// <seealso cref="RouteRequest"/>
    public enum RouteTaskKind
    {
        /// <summary>
        /// General conversation.
        /// </summary>
        /// <seealso cref="RouteTaskKind"/>
        /// <seealso cref="RouteOptions"/>
        /// <seealso cref="RouteRequest"/>
        Chat,
        /// <summary>
        /// Shorten or summarize content.
        /// </summary>
        /// <seealso cref="RouteTaskKind"/>
        /// <seealso cref="RouteOptions"/>
        /// <seealso cref="RouteRequest"/>
        Summarize,
        /// <summary>
        /// Rewrite or edit text.
        /// </summary>
        /// <seealso cref="RouteTaskKind"/>
        /// <seealso cref="RouteOptions"/>
        /// <seealso cref="RouteRequest"/>
        Rewrite,
        /// <summary>
        /// Complete text as the user types.
        /// </summary>
        /// <seealso cref="RouteTaskKind"/>
        /// <seealso cref="RouteOptions"/>
        /// <seealso cref="RouteRequest"/>
        Autocomplete,
        /// <summary>
        /// Extract structured data from text.
        /// </summary>
        /// <seealso cref="RouteTaskKind"/>
        /// <seealso cref="RouteOptions"/>
        /// <seealso cref="RouteRequest"/>
        StructuredExtract,
        /// <summary>
        /// Decide which tools to call.
        /// </summary>
        /// <seealso cref="RouteTaskKind"/>
        /// <seealso cref="RouteOptions"/>
        /// <seealso cref="RouteRequest"/>
        ToolPlanning,
        /// <summary>
        /// Write code or a formula.
        /// </summary>
        /// <seealso cref="RouteTaskKind"/>
        /// <seealso cref="RouteOptions"/>
        /// <seealso cref="RouteRequest"/>
        CodeOrFormula,
    }
}
