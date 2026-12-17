using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;


namespace Syncfusion.AI.Core;

/// <summary>
/// The added and removed line counts of a unified diff.
/// </summary>
/// <param name="Added">
/// The number of added lines.
/// </param>
/// <param name="Removed">
/// The number of removed lines.
/// </param>
/// <seealso cref="ChangeReviewViewModel"/>
public sealed record ChangeReviewDiffStats(int Added, int Removed);
