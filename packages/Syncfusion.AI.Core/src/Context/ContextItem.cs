using System.Text.Json.Serialization;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core
{
    /// <summary>
    /// One piece of information the agent may use as context, such as a control's state or a
    /// document.
    /// </summary>
    /// <remarks>
    /// The context engine ranks items by <c>Priority</c>, focus and recent use, then fits as many
    /// as the token budget allows.
    /// </remarks>
    /// <param name="Id">
    /// Unique identifier.
    /// </param>
    /// <param name="SourceKind">
    /// Where the item comes from.
    /// </param>
    /// <param name="Name">
    /// Display name, also used in the prompt.
    /// </param>
    /// <param name="Value">
    /// The item data, or <c>null</c>.
    /// </param>
    /// <param name="Description">
    /// Short description, or <c>null</c>.
    /// </param>
    /// <param name="Priority">
    /// Importance; higher values rank first. Defaults to 50.
    /// </param>
    /// <param name="Sensitivity">
    /// How sensitive the item is. Defaults to <c>ContextSensitivityKind.Internal</c>.
    /// </param>
    /// <param name="FieldSensitivities">
    /// Sensitivity per field of <paramref name="Value"/>, or <c>null</c>.
    /// </param>
    /// <param name="HasFocus">
    /// <c>true</c> when the user is working with this item now.
    /// </param>
    /// <param name="LastInteractedAgo">
    /// Seconds since the user last used the item, or <c>null</c>.
    /// </param>
    /// <param name="ValueFactory">
    /// Loads the value on demand, or <c>null</c>.
    /// </param>
    /// <seealso cref="IContextEngine"/>
    public sealed record ContextItem(
        string Id,
        ContextSourceKind SourceKind,
        string Name,
        object? Value = null,
        string? Description = null,
        int Priority = 50,
        ContextSensitivityKind Sensitivity = ContextSensitivityKind.Internal,
        IReadOnlyDictionary<string, ContextSensitivityKind>? FieldSensitivities = null,
        bool HasFocus = false,
        int? LastInteractedAgo = null,
        Func<CancellationToken, ValueTask<object?>>? ValueFactory = null);
}
