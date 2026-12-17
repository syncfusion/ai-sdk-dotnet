using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The kind of task a request belongs to.
/// </summary>
/// <seealso cref="RouteKeywordTaskHeuristic"/>
public enum RouteTaskClassificationKind
{
    /// <summary>
    /// No more specific task matched.
    /// </summary>
    /// <seealso cref="RouteTaskClassificationKind"/>
    /// <seealso cref="RouteTaskClassificationResult"/>
    General,
    /// <summary>
    /// Writing, fixing or explaining code.
    /// </summary>
    /// <seealso cref="RouteTaskClassificationKind"/>
    /// <seealso cref="RouteTaskClassificationResult"/>
    Coding,
    /// <summary>
    /// Pulling structured data out of text.
    /// </summary>
    /// <seealso cref="RouteTaskClassificationKind"/>
    /// <seealso cref="RouteTaskClassificationResult"/>
    Extraction,
    /// <summary>
    /// Shortening or summarizing content.
    /// </summary>
    /// <seealso cref="RouteTaskClassificationKind"/>
    /// <seealso cref="RouteTaskClassificationResult"/>
    Summarisation,
    /// <summary>
    /// Helping a user with an account or product problem.
    /// </summary>
    /// <seealso cref="RouteTaskClassificationKind"/>
    /// <seealso cref="RouteTaskClassificationResult"/>
    Support,
}
