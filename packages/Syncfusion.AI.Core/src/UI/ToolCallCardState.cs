using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;


namespace Syncfusion.AI.Core;

/// <summary>
/// The state of a tool call card.
/// </summary>
/// <seealso cref="A2UiPolicyDiagnosticCard"/>
public enum ToolCallCardState
{
    /// <summary>
    /// The call waits for the user's approval.
    /// </summary>
    /// <seealso cref="ToolCallCardState"/>
    AwaitingApproval,
    /// <summary>
    /// The tool is running.
    /// </summary>
    /// <seealso cref="ToolCallCardState"/>
    Running,
    /// <summary>
    /// The tool finished.
    /// </summary>
    /// <seealso cref="ToolCallCardState"/>
    Completed,
    /// <summary>
    /// The tool failed.
    /// </summary>
    /// <seealso cref="ToolCallCardState"/>
    Failed,
}
