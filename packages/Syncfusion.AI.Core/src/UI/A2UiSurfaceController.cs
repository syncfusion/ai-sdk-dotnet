using System.Text.Json.Nodes;


namespace Syncfusion.AI.Core;

/// <summary>
/// Creates, updates and destroys surfaces, dispatching catalogId, surfaceId, theme and content
/// shape.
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
/// controller.Subscribe((surfaceId, change) =&gt; Console.WriteLine($"{surfaceId}: {change}"));
///
/// var content = JsonNode.Parse("""{"component":"Text","text":"Hello"}""");
/// var surface = controller.CreateSurface("basic", "main", content);
/// Console.WriteLine(surface.Id); // created: main (from the listener), then main
/// Console.WriteLine(controller.Registry.Size); // 1
/// </code>
/// </example>
/// <param name="catalogs">
/// The known catalogs, or <c>null</c> for one with only <c>default</c>.
/// </param>
/// <param name="registry">
/// Where surfaces are stored, or <c>null</c> for a new registry.
/// </param>
/// <seealso cref="A2UiCatalogRegistry"/>
/// <seealso cref="A2UiSurfaceRegistry"/>
public sealed class A2UiSurfaceController(A2UiCatalogRegistry? catalogs = null, A2UiSurfaceRegistry? registry = null)
{
    private readonly A2UiCatalogRegistry _catalogs = catalogs ?? new();
    private readonly List<Action<string, string>> _listeners = [];

    /// <summary>
    /// The surface registry.
    /// </summary>
    /// <seealso cref="A2UiSurfaceController"/>
    /// <seealso cref="A2UiSurfaceRegistry"/>
    public A2UiSurfaceRegistry Registry { get; } = registry ?? new();

    /// <summary>
    /// Returns the lone child of single-child content, or <c>null</c> for an array of several
    /// children.
    /// </summary>
    /// <param name="content">
    /// An object, or an array of children.
    /// </param>
    /// <seealso cref="A2UiSurfaceController"/>
    public static JsonNode? ExtractSingleChild(JsonNode content) =>
        content is JsonArray a ? (a.Count == 1 ? a[0] : null) : content;

    /// <summary>
    /// Subscribes to (type, surfaceId) events: created, updated, destroyed.
    /// </summary>
    /// <param name="listener">
    /// Called with the event type and the surface id.
    /// </param>
    /// <seealso cref="A2UiSurfaceController"/>
    public void Subscribe(Action<string, string> listener) => _listeners.Add(listener);

    /// <summary>
    /// Validates createSurface parameters.
    /// </summary>
    /// <param name="catalogId">
    /// The catalog that renders the surface. It must be registered.
    /// </param>
    /// <param name="surfaceId">
    /// The new surface's id. It must not be in use.
    /// </param>
    /// <param name="theme">
    /// <c>light</c>, <c>dark</c> or <c>null</c>.
    /// </param>
    /// <param name="content">
    /// The content: a non-empty object or array.
    /// </param>
    /// <seealso cref="A2UiSurfaceController"/>
    public void ValidateCreateSurfaceParameters(string? catalogId, string? surfaceId, string? theme, JsonNode? content)
    {
        if (string.IsNullOrEmpty(catalogId)) throw new ArgumentException("catalogId is required.");
        if (!_catalogs.Has(catalogId)) throw new InvalidOperationException($"Unknown catalogId '{catalogId}'.");
        if (string.IsNullOrEmpty(surfaceId)) throw new ArgumentException("surfaceId is required.");
        if (Registry.Get(surfaceId) is not null) throw new InvalidOperationException($"Surface '{surfaceId}' is already registered.");
        if (theme is not (null or "light" or "dark")) throw new ArgumentException("theme must be 'light', 'dark' or null.");
        if (!IsNonEmpty(content)) throw new ArgumentException("content must be a non-empty object or array.");
    }

    /// <summary>
    /// Creates and registers a surface. A null theme inherits from
    /// <paramref name="parentSurfaceId"/>.
    /// </summary>
    /// <param name="catalogId">
    /// The catalog that renders the surface. It must be registered.
    /// </param>
    /// <param name="surfaceId">
    /// The new surface's id. It must not be in use.
    /// </param>
    /// <param name="content">
    /// The content: a non-empty object or array.
    /// </param>
    /// <param name="theme">
    /// <c>light</c> or <c>dark</c>, or <c>null</c> to use the parent surface's theme.
    /// </param>
    /// <param name="contentType">
    /// <c>single-child</c> for one child, or <c>null</c> to treat any content that is not an array
    /// as one child.
    /// </param>
    /// <param name="parentSurfaceId">
    /// The surface whose theme is used when <paramref name="theme"/> is <c>null</c>, or
    /// <c>null</c>.
    /// </param>
    /// <seealso cref="A2UiSurfaceController"/>
    /// <seealso cref="A2UiSurface"/>
    public A2UiSurface CreateSurface(string? catalogId, string? surfaceId, JsonNode? content, string? theme = null, string? contentType = null, string? parentSurfaceId = null)
    {
        ValidateCreateSurfaceParameters(catalogId, surfaceId, theme, content);
        var effective = theme ?? (parentSurfaceId is null ? null : Registry.Get(parentSurfaceId)?.Theme);
        var surface = Build(surfaceId!, catalogId!, _catalogs.FindRendererForCatalog(catalogId!), effective, content!, contentType);
        Registry.Register(surfaceId!, surface);
        Emit("created", surfaceId!);
        return surface;
    }

    /// <summary>
    /// Replaces the content, keeping id, catalog and theme.
    /// </summary>
    /// <param name="surfaceId">
    /// The surface. It must exist.
    /// </param>
    /// <param name="content">
    /// The content: a non-empty object or array.
    /// </param>
    /// <param name="contentType">
    /// <c>single-child</c> for one child, or <c>null</c> to treat any content that is not an array
    /// as one child.
    /// </param>
    /// <seealso cref="A2UiSurfaceController"/>
    /// <seealso cref="A2UiSurface"/>
    public A2UiSurface UpdateSurface(string surfaceId, JsonNode? content, string? contentType = null)
    {
        var current = Registry.Get(surfaceId) ?? throw new InvalidOperationException($"Unknown surface '{surfaceId}'.");
        if (!IsNonEmpty(content)) throw new ArgumentException("content must be a non-empty object or array.");
        var next = Build(surfaceId, current.CatalogId, current.Renderer, current.Theme, content!, contentType);
        Registry.Unregister(surfaceId);
        Registry.Register(surfaceId, next);
        Emit("updated", surfaceId);
        return next;
    }

    /// <summary>
    /// Removes a surface and tells subscribers.
    /// </summary>
    /// <param name="surfaceId">
    /// The surface.
    /// </param>
    /// <seealso cref="A2UiSurfaceController"/>
    public bool DestroySurface(string surfaceId)
    {
        var removed = Registry.Unregister(surfaceId);
        if (removed) Emit("destroyed", surfaceId);
        return removed;
    }

    /// <summary>
    /// Gets a surface, or <c>null</c>.
    /// </summary>
    /// <param name="surfaceId">
    /// The surface.
    /// </param>
    /// <seealso cref="A2UiSurfaceController"/>
    /// <seealso cref="A2UiSurface"/>
    public A2UiSurface? GetSurface(string surfaceId) => Registry.Get(surfaceId);

    private static bool IsNonEmpty(JsonNode? c) => c switch { JsonArray a => a.Count > 0, JsonObject o => o.Count > 0, _ => false };

    private void Emit(string type, string id) { foreach (var l in _listeners.ToArray()) l(type, id); }

    private static A2UiSurface Build(string id, string catalog, object renderer, string? theme, JsonNode content, string? contentType)
    {
        var single = contentType == "single-child" || (contentType is null && content is not JsonArray);
        var copy = JsonNode.Parse(content.ToJsonString())!;
        List<JsonNode?> children = [];
        if (single) children.Add(ExtractSingleChild(copy)?.DeepClone());
        else foreach (var c in (JsonArray)copy) children.Add(c?.DeepClone());
        IReadOnlyDictionary<string, string> css = theme switch
        {
            "light" => new Dictionary<string, string> { ["--bg-color"] = "white", ["--text-color"] = "black" },
            "dark" => new Dictionary<string, string> { ["--bg-color"] = "black", ["--text-color"] = "white" },
            _ => new Dictionary<string, string>(),
        };
        return new A2UiSurface(id, catalog, renderer, theme, css, single, children);
    }
}
