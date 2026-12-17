namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// A fixed list of allowed UI component types, compared case-sensitively.
    /// </summary>
    /// <example>
    /// <code>
    /// var palette = new A2UiCatalogPalette("default", ["Card", "Button"]);
    /// bool ok = palette.IsComponentAllowed("Card"); // true
    /// </code>
    /// </example>
    /// <seealso cref="IA2UiCatalogPalette"/>
    public sealed class A2UiCatalogPalette : IA2UiCatalogPalette
    {
        /// <summary>
        /// Creates a palette.
        /// </summary>
        /// <param name="paletteId">
        /// Palette identifier.
        /// </param>
        /// <param name="allowedComponents">
        /// The allowed component type names.
        /// </param>
        /// <exception cref="ArgumentException">
        /// <paramref name="paletteId"/> is <c>null</c>, empty or white space.
        /// </exception>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="allowedComponents"/> is <c>null</c>.
        /// </exception>
        /// <seealso cref="RunSpanKind"/>
        public A2UiCatalogPalette(string paletteId, IEnumerable<string> allowedComponents)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(paletteId);
            ArgumentNullException.ThrowIfNull(allowedComponents);
            Id = paletteId;
            AllowedComponents = new HashSet<string>(allowedComponents, StringComparer.Ordinal);
        }

        /// <summary>
        /// Gets the palette identifier.
        /// </summary>
        /// <seealso cref="A2UiCatalogPalette"/>
        public string Id { get; }
        /// <summary>
        /// Gets the allowed component type names.
        /// </summary>
        /// <seealso cref="A2UiCatalogPalette"/>
        public IReadOnlySet<string> AllowedComponents { get; }

        /// <summary>
        /// Checks whether a component type is allowed.
        /// </summary>
        /// <param name="componentType">
        /// The component type name.
        /// </param>
        /// <returns>
        /// <c>false</c> for <c>null</c>, empty or white-space names; otherwise <c>true</c> if the
        /// name is in <see cref="AllowedComponents"/>.
        /// </returns>
        /// <seealso cref="A2UiCatalogPalette"/>
        public bool IsComponentAllowed(string componentType) =>
            !string.IsNullOrWhiteSpace(componentType) && AllowedComponents.Contains(componentType);

        /// <summary>
        /// Creates a capabilities description of this palette.
        /// </summary>
        /// <param name="supportedSchemaVersion">
        /// Schema version to report. Defaults to <c>0.9</c>.
        /// </param>
        /// <returns>
        /// A <see cref="A2UiCatalogCapabilities"/> with sorted component names.
        /// </returns>
        /// <seealso cref="A2UiCatalogPalette"/>
        /// <seealso cref="A2UiCatalogCapabilities"/>
        public A2UiCatalogCapabilities ToCapabilities(string supportedSchemaVersion = "0.9") =>
            new(Id, string.IsNullOrWhiteSpace(supportedSchemaVersion) ? "0.9" : supportedSchemaVersion.Trim().TrimStart('v', 'V'), AllowedComponents.Order(StringComparer.Ordinal).ToList());
    }
}
