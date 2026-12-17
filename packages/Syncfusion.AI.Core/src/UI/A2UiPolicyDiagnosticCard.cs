using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;


namespace Syncfusion.AI.Core;

/// <summary>
/// A message that explains why a generated UI was blocked, for example because it used a component
/// that is not allowed.
/// </summary>
/// <param name="SurfaceId">
/// The surface that was blocked.
/// </param>
/// <param name="DisallowedComponentType">
/// The component type that was refused.
/// </param>
/// <param name="Reason">
/// A readable explanation.
/// </param>
/// <param name="RuleId">
/// The rule that blocked it. Defaults to <c>a2ui.catalog.whitelist</c>.
/// </param>
/// <seealso cref="A2UiSurfaceViewModel"/>
public sealed record A2UiPolicyDiagnosticCard(
    string SurfaceId,
    string DisallowedComponentType,
    string Reason,
    string RuleId = "a2ui.catalog.whitelist");
