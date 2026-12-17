using System.Collections.Concurrent;


namespace Syncfusion.AI.Core;

/// <summary>
/// Stores live surfaces by id.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Core;
/// using System.Text.Json.Nodes;
///
/// var catalogs = new A2UiCatalogRegistry();
/// catalogs.Register("basic", new object());
/// var controller = new A2UiSurfaceController(catalogs);
/// controller.CreateSurface("basic", "main", JsonNode.Parse("""{"component":"Text"}"""));
///
/// A2UiSurfaceRegistry registry = controller.Registry;
/// Console.WriteLine(registry.Get("main")?.CatalogId); // basic
/// Console.WriteLine(registry.Unregister("main")); // True
/// Console.WriteLine(registry.Size); // 0
/// </code>
/// </example>
/// <seealso cref="A2UiSurfaceController"/>
public sealed class A2UiSurfaceRegistry
{
    private readonly ConcurrentDictionary<string, A2UiSurface> _surfaces = new(StringComparer.Ordinal);

    /// <summary>
    /// Stores a surface. Throws if the id is taken.
    /// </summary>
    /// <param name="surfaceId">
    /// The surface's id. It must not be in use.
    /// </param>
    /// <param name="surface">
    /// The surface.
    /// </param>
    /// <seealso cref="A2UiSurfaceRegistry"/>
    /// <seealso cref="A2UiSurface"/>
    public void Register(string surfaceId, A2UiSurface surface)
    {
        if (!_surfaces.TryAdd(surfaceId, surface)) throw new InvalidOperationException($"Surface '{surfaceId}' is already registered.");
    }

    /// <summary>
    /// Gets a surface, or <c>null</c>.
    /// </summary>
    /// <param name="surfaceId">
    /// The surface.
    /// </param>
    /// <seealso cref="A2UiSurfaceRegistry"/>
    /// <seealso cref="A2UiSurface"/>
    public A2UiSurface? Get(string surfaceId) => _surfaces.GetValueOrDefault(surfaceId);

    /// <summary>
    /// Removes a surface.
    /// </summary>
    /// <param name="surfaceId">
    /// The surface.
    /// </param>
    /// <seealso cref="A2UiSurfaceRegistry"/>
    public bool Unregister(string surfaceId) => _surfaces.TryRemove(surfaceId, out _);

    /// <summary>
    /// Number of live surfaces.
    /// </summary>
    /// <seealso cref="A2UiSurfaceRegistry"/>
    public int Size => _surfaces.Count;
}
