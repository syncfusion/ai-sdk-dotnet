using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;


namespace Syncfusion.AI.Core;

/// <summary>
/// One component of a generated UI surface.
/// </summary>
/// <param name="Id">
/// The component identifier.
/// </param>
/// <param name="Type">
/// The component type, such as <c>Button</c>.
/// </param>
/// <param name="BindingPath">
/// JSON Pointer to the data this component shows or edits, or <c>null</c>.
/// </param>
/// <param name="ActionId">
/// The action the component triggers, or <c>null</c>.
/// </param>
/// <param name="LinkedToolName">
/// The tool the action runs, or <c>null</c>.
/// </param>
/// <param name="Children">
/// Identifiers of child components, or <c>null</c>.
/// </param>
/// <param name="RawNode">
/// The component as it was received, or <c>null</c>.
/// </param>
/// <seealso cref="A2UiSurfaceViewModel"/>
public sealed record A2UiComponentNode(
    string Id,
    string Type,
    string? BindingPath = null,
    string? ActionId = null,
    string? LinkedToolName = null,
    IReadOnlyList<string>? Children = null,
    JsonElement? RawNode = null);
