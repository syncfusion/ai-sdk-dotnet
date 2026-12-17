using System.Collections.Concurrent;


namespace Syncfusion.AI.Core;

/// <summary>
/// Maps catalog ids to renderers. The <c>default</c> catalog always exists.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Core;
/// using System.Text.Json.Nodes;
///
/// var catalogs = new A2UiCatalogRegistry();
/// catalogs.Register("basic", new object());
/// Console.WriteLine(catalogs.Has("basic")); // True
/// Console.WriteLine(catalogs.Has("other")); // False
/// </code>
/// </example>
/// <seealso cref="A2UiSurfaceController"/>
public sealed class A2UiCatalogRegistry
{
    private readonly ConcurrentDictionary<string, object> _renderers = new(StringComparer.Ordinal) { ["default"] = "default" };

    /// <summary>
    /// Registers a renderer for a catalog.
    /// </summary>
    /// <param name="catalogId">
    /// The catalog. It must not be empty.
    /// </param>
    /// <param name="renderer">
    /// The renderer for the catalog. It replaces any earlier one.
    /// </param>
    /// <seealso cref="A2UiCatalogRegistry"/>
    public void Register(string catalogId, object renderer)
    {
        ArgumentException.ThrowIfNullOrEmpty(catalogId);
        _renderers[catalogId] = renderer;
    }

    /// <summary>
    /// Whether the catalog is known.
    /// </summary>
    /// <param name="catalogId">
    /// The catalog.
    /// </param>
    /// <seealso cref="A2UiCatalogRegistry"/>
    public bool Has(string catalogId) => _renderers.ContainsKey(catalogId);

    /// <summary>
    /// Gets the renderer for the catalog.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The catalog is unknown.
    /// </exception>
    /// <param name="catalogId">
    /// The catalog.
    /// </param>
    /// <seealso cref="A2UiCatalogRegistry"/>
    public object FindRendererForCatalog(string catalogId) =>
        _renderers.TryGetValue(catalogId, out var r) ? r : throw new InvalidOperationException($"Unknown catalogId '{catalogId}'.");
}
