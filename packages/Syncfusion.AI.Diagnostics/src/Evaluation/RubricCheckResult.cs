using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// The result of one check.
/// </summary>
/// <param name="Noul">
/// The judge's score.
/// </param>
/// <param name="Pass">
/// <c>true</c> if the check passed.
/// </param>
/// <param name="Error">
/// An error message, or <c>null</c>.
/// </param>
internal sealed record RubricCheckResult(
    double Noul,
    bool Pass,
    string? Error = null);
