using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// The result of a whole rubric.
/// </summary>
/// <param name="Status">
/// The overall status.
/// </param>
/// <param name="PerCheck">
/// The result of each check.
/// </param>
/// <param name="PerGroup">
/// Whether each group passed.
/// </param>
internal sealed record RubricResult(
    string Status,
    IReadOnlyDictionary<string, RubricCheckResult> PerCheck,
    IReadOnlyDictionary<string, bool> PerGroup);
