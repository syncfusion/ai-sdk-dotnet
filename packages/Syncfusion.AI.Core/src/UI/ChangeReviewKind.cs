using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;


namespace Syncfusion.AI.Core;

// ============================================================================
// Change review, inline prompt and artifact workspace view models
// ============================================================================

/// <summary>
/// The kind of content a change review shows.
/// </summary>
/// <seealso cref="ChangeReviewViewModel"/>
public enum ChangeReviewKind
{
    /// <summary>
    /// Plain text changes.
    /// </summary>
    /// <seealso cref="ChangeReviewKind"/>
    /// <seealso cref="ChangeReviewViewModel"/>
    /// <seealso cref="InlinePromptViewModel"/>
    Text,
    /// <summary>
    /// Changes to table cells.
    /// </summary>
    /// <seealso cref="ChangeReviewKind"/>
    /// <seealso cref="ChangeReviewViewModel"/>
    /// <seealso cref="InlinePromptViewModel"/>
    Tabular,
    /// <summary>
    /// Changes to JSON or code.
    /// </summary>
    /// <seealso cref="ChangeReviewKind"/>
    /// <seealso cref="ChangeReviewViewModel"/>
    /// <seealso cref="InlinePromptViewModel"/>
    JsonOrCode,
}
