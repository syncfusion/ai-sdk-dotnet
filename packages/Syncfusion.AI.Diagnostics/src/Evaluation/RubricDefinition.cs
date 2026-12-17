using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// A set of checks that a judge uses to evaluate an agent.
/// </summary>
/// <param name="Groups">
/// The groups.
/// </param>
internal sealed record RubricDefinition(
    IReadOnlyList<RubricGroup> Groups);
