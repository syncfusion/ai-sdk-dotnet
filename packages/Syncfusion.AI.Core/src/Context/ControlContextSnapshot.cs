using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// A short description of a control's current state, sent to the model as context.
/// </summary>
/// <param name="ControlId">
/// The control identifier.
/// </param>
/// <param name="ControlType">
/// The control type, such as <c>SfGrid</c>.
/// </param>
/// <param name="SchemaSummary">
/// The control's fields or structure, as JSON.
/// </param>
/// <param name="CurrentSelection">
/// What the user has selected, as JSON.
/// </param>
/// <param name="ActiveState">
/// Other state such as filters or sorts, as JSON.
/// </param>
/// <param name="EstimatedTokens">
/// Estimated tokens the snapshot uses.
/// </param>
/// <seealso cref="ContextEngine"/>
public sealed record ControlContextSnapshot(
    string ControlId,
    string ControlType,
    JsonElement SchemaSummary,
    JsonElement CurrentSelection,
    JsonElement ActiveState,
    int EstimatedTokens);
