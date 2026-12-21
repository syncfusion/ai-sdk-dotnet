namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// Describes what UI components a host can render.
    /// </summary>
    /// <param name="PaletteId">
    /// Identifier of the palette.
    /// </param>
    /// <param name="SupportedSchemaVersion">
    /// Schema version the host understands.
    /// </param>
    /// <param name="AllowedComponents">
    /// Allowed component type names, sorted.
    /// </param>
    /// <seealso cref="A2UiCatalogPalette.ToCapabilities"/>
    public sealed record A2UiCatalogCapabilities(
        string PaletteId,
        string SupportedSchemaVersion,
        IReadOnlyList<string> AllowedComponents);
}
