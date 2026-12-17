using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// A group of checks in a rubric.
/// </summary>
/// <param name="Id">
/// The group.
/// </param>
/// <param name="SuccessCriteria">
/// How the group passes: <c>all</c> or <c>any</c> of the checks. The default is <c>all</c>.
/// </param>
/// <param name="Checks">
/// The checks, or <c>null</c>.
/// </param>
/// <param name="Outputs">
/// The outputs, or <c>null</c>.
/// </param>
internal sealed record RubricGroup(
    string Id,
    string SuccessCriteria = "all",
    IReadOnlyList<RubricCheck>? Checks = null,
    IReadOnlyList<RubricOutput>? Outputs = null);
