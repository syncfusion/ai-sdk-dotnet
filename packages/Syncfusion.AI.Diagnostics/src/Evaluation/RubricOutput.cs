using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// A request for the judge to describe something instead of checking it.
/// </summary>
/// <param name="Id">
/// The output.
/// </param>
/// <param name="Instruction">
/// The instruction for the judge.
/// </param>
internal sealed record RubricOutput(
    string Id,
    string Instruction);
