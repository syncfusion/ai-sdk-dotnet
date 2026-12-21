using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;


namespace Syncfusion.AI.Core;

/// <summary>
/// A message that a UI sent back, read by <see cref="A2UiSurfaceViewModel.ParseClientMessage"/>.
/// </summary>
/// <param name="SurfaceId">
/// The surface.
/// </param>
/// <param name="ActionId">
/// The action.
/// </param>
/// <param name="ComponentId">
/// The component.
/// </param>
/// <param name="UpdatedDataModel">
/// The updated data model, or <c>null</c> if the message holds none.
/// </param>
/// <param name="LinkedToolName">
/// The linked tool name, or <c>null</c> if there is none.
/// </param>
/// <seealso cref="A2UiSurfaceViewModel"/>
public sealed record A2UiParsedClientMessage(
    string SurfaceId,
    string ActionId,
    string ComponentId,
    JsonElement? UpdatedDataModel,
    string? LinkedToolName);
