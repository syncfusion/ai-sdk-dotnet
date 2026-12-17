namespace Syncfusion.AI.Core;

/// <summary>
/// A model routing choice shown in the trace panel.
/// </summary>
/// <param name="ProviderId">
/// The provider, or <c>null</c>.
/// </param>
/// <param name="ModelId">
/// The model, or <c>null</c>.
/// </param>
/// <param name="Attributes">
/// Extra span attributes, or <c>null</c>.
/// </param>
/// <seealso cref="TracePanelTabs"/>
public sealed record TracePanelRouting(string? ProviderId, string? ModelId, IReadOnlyDictionary<string, string>? Attributes);
