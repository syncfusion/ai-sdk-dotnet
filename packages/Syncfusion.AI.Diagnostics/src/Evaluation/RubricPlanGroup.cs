using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// A group of a rubric, prepared for scoring.
/// </summary>
/// <param name="Id">
/// The group.
/// </param>
/// <param name="Mode">
/// How the group passes.
/// </param>
/// <param name="CheckIds">
/// The checks in the group.
/// </param>
/// <param name="Checks">
/// The checks with their instruction, expected result and threshold.
/// </param>
internal sealed record RubricPlanGroup(
    string Id,
    string Mode,
    IReadOnlyList<string> CheckIds,
    IReadOnlyList<(string Id, string Instruction, bool ExpectedResult, double Threshold)> Checks);
