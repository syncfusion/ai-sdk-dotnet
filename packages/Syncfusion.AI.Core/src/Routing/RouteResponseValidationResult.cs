using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The result of checking a model answer.
/// </summary>
/// <param name="IsValid">
/// <c>true</c> if the answer is usable.
/// </param>
/// <param name="RunFailureKind">
/// The reason it is not usable, such as <c>empty_response</c>, <c>unexpected_length</c>,
/// <c>invalid_json</c> or <c>schema_mismatch</c>.
/// </param>
/// <seealso cref="RouteResponseValidator"/>
public sealed record RouteResponseValidationResult(
    bool IsValid,
    string? RunFailureKind = null);
