namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// Defines which UI component types a host allows in generated UI.
    /// </summary>
    /// <seealso cref="A2UiCatalogPalette"/>
    public interface IA2UiCatalogPalette
    {
        /// <summary>
        /// Gets the palette identifier.
        /// </summary>
        /// <seealso cref="IA2UiCatalogPalette"/>
        string Id { get; }
        /// <summary>
        /// Gets the allowed component type names.
        /// </summary>
        /// <seealso cref="IA2UiCatalogPalette"/>
        IReadOnlySet<string> AllowedComponents { get; }
        /// <summary>
        /// Checks whether a component type is allowed.
        /// </summary>
        /// <param name="componentType">
        /// The component type name.
        /// </param>
        /// <returns>
        /// <c>true</c> if the type is allowed.
        /// </returns>
        /// <seealso cref="IA2UiCatalogPalette"/>
        bool IsComponentAllowed(string componentType);
    }
}
