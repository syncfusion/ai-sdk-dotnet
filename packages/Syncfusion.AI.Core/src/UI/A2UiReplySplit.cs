using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;


namespace Syncfusion.AI.Core;

/// <summary>
/// An answer split into its text and the UI definition it held.
/// </summary>
/// <param name="CleanProse">
/// The text without the UI block.
/// </param>
/// <param name="ExtractedJson">
/// The extracted UI JSON, or <c>null</c> if the answer held none.
/// </param>
/// <seealso cref="A2UiReplySplitter"/>
public sealed record A2UiReplySplit(string CleanProse, string? ExtractedJson);
