using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// A rubric, prepared for scoring.
/// </summary>
/// <param name="Groups">
/// The groups.
/// </param>
internal sealed record RubricPlan(
    IReadOnlyList<RubricPlanGroup> Groups);
