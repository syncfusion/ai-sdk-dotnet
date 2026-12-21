using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;


namespace Syncfusion.AI.Core;

/// <summary>
/// The state of one generated UI surface: its components, its data and the tools its buttons run.
/// </summary>
/// <remarks>
/// <para>
/// The model describes a UI as a list of messages. This class applies the messages in order: update
/// components,
/// update data, or delete the surface. If a palette is given, a component that is not in it blocks
/// the whole surface
/// and <see cref="PolicyDiagnosticCard"/> explains why.
/// </para>
/// <para>
/// Data is read and written with JSON Pointers. Pointers that contain <c>__proto__</c>,
/// <c>constructor</c> or
/// <c>prototype</c> are refused.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// var surface = new A2UiSurfaceViewModel(uiDefinition, palette);
/// if (!surface.IsBlocked)
/// {
///     surface.UpdateComponentValue("name-input", "Ada");
///     var message = surface.BuildClientMessage("submit", "submit-button");
/// }
/// </code>
/// </example>
/// <seealso cref="A2UiGuardrailErrorRecord"/>
public sealed class A2UiSurfaceViewModel
{
    /// <summary>
    /// The protocol versions that are accepted: <c>0.9</c>, <c>0.9.1</c> and <c>1.0</c>, with or
    /// without a leading <c>v</c>.
    /// </summary>
    /// <seealso cref="A2UiSurfaceViewModel"/>
    public static readonly IReadOnlyList<string> SupportedVersions = ["0.9", "0.9.1", "1.0", "v0.9", "v0.9.1", "v1.0"];
    private static readonly HashSet<string> ForbiddenPointerSegments = new(StringComparer.Ordinal)
    {
        "__proto__",
        "constructor",
        "prototype",
    };

    // Tags that run code, send a form, redirect, restyle or rebase the page, event handler
    // attributes, and links with a script scheme.
    // It runs on JSON text, where a quote is escaped with a backslash.
    private static readonly System.Text.RegularExpressions.Regex DangerousHtmlRegex =
        new(@"<\s*(?:script|iframe|object|embed|form|meta|base|style|link)\b|\bon[a-z]+\s*=|\bsrcdoc\s*=|\b(?:href|src|action|formaction|xlink:href)\s*=\s*\\?[""']?\s*(?:javascript|vbscript|data)\s*:", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    private readonly IA2UiCatalogPalette? _palette;
    private readonly List<A2UiComponentNode> _components = [];
    private readonly Dictionary<string, string> _boundToolsByAction = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _boundToolsByComponent = new(StringComparer.Ordinal);
    private readonly IReadOnlyList<JsonElement> _messages;
    private JsonObject _dataModel = [];

    private static string NormalizeVersion(string? version)
    {
        var raw = string.IsNullOrWhiteSpace(version) ? "0.9" : version.Trim();
        return raw.StartsWith('v') || raw.StartsWith('V') ? raw[1..] : raw;
    }

    private static void AssertSafePointerSegments(IEnumerable<string> segments)
    {
        foreach (var seg in segments)
        {
            if (ForbiddenPointerSegments.Contains(seg))
                throw new InvalidOperationException($"Disallowed prototype-polluting JSON Pointer segment '{seg}'.");
        }
    }

    /// <summary>
    /// Creates a surface and applies the messages of a UI definition.
    /// </summary>
    /// <param name="definition">
    /// The UI definition.
    /// </param>
    /// <param name="palette">
    /// The components that are allowed, or <c>null</c> to allow all.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="definition"/> is <c>null</c>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// The protocol version is not supported.
    /// </exception>
    /// <seealso cref="A2UiGuardrailErrorRecord"/>
    public A2UiSurfaceViewModel(UIDefinition definition, IA2UiCatalogPalette? palette = null)
    {
        ArgumentNullException.ThrowIfNull(definition);
        Id = definition.SurfaceId;
        var normalized = NormalizeVersion(definition.Version);
        if (normalized is not ("0.9" or "0.9.1" or "1.0"))
            throw new ArgumentException($"Unsupported A2UI protocol version '{definition.Version}'. Supported versions: 0.9, 0.9.1, 1.0.", nameof(definition));
        Version = normalized;
        RenderTarget = definition.RenderTarget ?? "inline";
        CatalogPaletteId = definition.CatalogPaletteId ?? palette?.Id ?? "syncfusion-a2ui-catalog";
        _palette = palette;
        _messages = definition.Messages ?? [];
        ProcessMessages(_messages);
    }

    /// <summary>
    /// Gets the surface identifier.
    /// </summary>
    /// <seealso cref="A2UiSurfaceViewModel"/>
    public string Id { get; }
    /// <summary>
    /// Gets the protocol version. It is <c>0.9</c> when the definition has none.
    /// </summary>
    /// <seealso cref="A2UiSurfaceViewModel"/>
    public string Version { get; }
    /// <summary>
    /// Gets where the surface is shown. It is <c>inline</c> when the definition has none.
    /// </summary>
    /// <seealso cref="A2UiSurfaceViewModel"/>
    public string RenderTarget { get; }
    /// <summary>
    /// Gets the identifier of the component palette in use.
    /// </summary>
    /// <seealso cref="A2UiSurfaceViewModel"/>
    public string CatalogPaletteId { get; }
    /// <summary>
    /// Gets whether the surface was deleted by the model.
    /// </summary>
    /// <seealso cref="A2UiSurfaceViewModel"/>
    public bool IsDeleted { get; private set; }
    /// <summary>
    /// Gets whether the surface was blocked by the component palette.
    /// </summary>
    /// <seealso cref="A2UiSurfaceViewModel"/>
    public bool IsBlocked => PolicyDiagnosticCard is not null;
    /// <summary>
    /// Gets the explanation of why the surface was blocked, or <c>null</c>.
    /// </summary>
    /// <seealso cref="A2UiSurfaceViewModel"/>
    /// <seealso cref="A2UiPolicyDiagnosticCard"/>
    public A2UiPolicyDiagnosticCard? PolicyDiagnosticCard { get; private set; }
    /// <summary>
    /// Gets the guardrail trace span recorded when the surface was blocked, or <c>null</c>.
    /// </summary>
    /// <seealso cref="A2UiSurfaceViewModel"/>
    public RunSpan? GuardrailSpan { get; private set; }
    /// <summary>
    /// Gets the guardrail finding recorded when the surface was blocked, or <c>null</c>.
    /// </summary>
    /// <seealso cref="A2UiSurfaceViewModel"/>
    public GuardrailFinding? GuardrailFinding { get; private set; }
    /// <summary>
    /// Gets the components of the surface.
    /// </summary>
    /// <seealso cref="A2UiSurfaceViewModel"/>
    /// <seealso cref="A2UiComponentNode"/>
    public IReadOnlyList<A2UiComponentNode> Components => _components;
    /// <summary>
    /// Gets the tool that each action runs, by action identifier.
    /// </summary>
    /// <seealso cref="A2UiSurfaceViewModel"/>
    public IReadOnlyDictionary<string, string> BoundToolsByAction => _boundToolsByAction;
    /// <summary>
    /// Gets the A2UI messages that build the surface.
    /// </summary>
    /// <seealso cref="A2UiSurfaceViewModel"/>
    public IReadOnlyList<JsonElement> Messages => _messages;

    /// <summary>
    /// Returns the surface's A2UI messages as JSON.
    /// </summary>
    /// <returns>
    /// A JSON object with a <c>messages</c> array.
    /// </returns>
    /// <seealso cref="A2UiSurfaceViewModel"/>
    public string GetMessagesJson() =>
        JsonSerializer.Serialize(new { messages = _messages }, JsonWireFormat.Options);

    /// <summary>
    /// Returns the A2UI messages that build the surface.
    /// </summary>
    /// <returns>
    /// The messages.
    /// </returns>
    /// <seealso cref="A2UiSurfaceViewModel"/>
    public IReadOnlyList<JsonElement> ToA2UiMessages() => _messages;

    /// <summary>
    /// Gets a copy of the whole data model.
    /// </summary>
    /// <returns>
    /// The data model as JSON.
    /// </returns>
    /// <seealso cref="A2UiSurfaceViewModel"/>
    public JsonElement GetDataModel()
    {
        using var doc = JsonDocument.Parse(_dataModel.ToJsonString());
        return doc.RootElement.Clone();
    }

    /// <summary>
    /// Reads a value from the data model.
    /// </summary>
    /// <param name="pointer">
    /// A JSON Pointer such as <c>/user/name</c>. An empty pointer or <c>/</c> returns the whole
    /// model.
    /// </param>
    /// <returns>
    /// The value, or <c>null</c> if the path does not exist.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The pointer contains a disallowed segment.
    /// </exception>
    /// <seealso cref="A2UiSurfaceViewModel"/>
    public JsonElement? GetPointerValue(string pointer)
    {
        if (string.IsNullOrWhiteSpace(pointer) || pointer == "/")
            return GetDataModel();

        var segments = pointer.TrimStart('/').Split('/')
            .Select(s => s.Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal))
            .ToArray();
        AssertSafePointerSegments(segments);
        JsonNode? current = _dataModel;
        foreach (var seg in segments)
        {
            if (current is JsonObject obj && obj.TryGetPropertyValue(seg, out var next))
                current = next;
            else
                return null;
        }
        if (current is null) return null;
        using var doc = JsonDocument.Parse(current.ToJsonString());
        return doc.RootElement.Clone();
    }

    /// <summary>
    /// Writes a value to the data model, creating missing objects along the path.
    /// </summary>
    /// <param name="pointer">
    /// A JSON Pointer that starts with <c>/</c>.
    /// </param>
    /// <param name="value">
    /// The value to write, or <c>null</c>.
    /// </param>
    /// <exception cref="ArgumentException">
    /// The pointer does not start with <c>/</c>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The pointer contains a disallowed segment.
    /// </exception>
    /// <seealso cref="A2UiSurfaceViewModel"/>
    public void SetPointerValue(string pointer, object? value)
    {
        if (string.IsNullOrWhiteSpace(pointer) || !pointer.StartsWith('/'))
            throw new ArgumentException("JSON Pointer must start with '/'.", nameof(pointer));

        var segments = pointer.TrimStart('/').Split('/')
            .Select(s => s.Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal))
            .ToArray();
        AssertSafePointerSegments(segments);
        JsonObject current = _dataModel;
        for (var i = 0; i < segments.Length - 1; i++)
        {
            var seg = segments[i];
            if (!current.TryGetPropertyValue(seg, out var child) || child is not JsonObject childObj)
            {
                childObj = [];
                current[seg] = childObj;
            }
            current = childObj;
        }
        var leaf = segments[^1];
        current[leaf] = value is null
            ? null
            : JsonNode.Parse(JsonSerializer.Serialize(value, JsonWireFormat.Options));
    }

    /// <summary>
    /// Finds the tool that an action runs.
    /// </summary>
    /// <param name="actionId">
    /// The action, or <c>null</c>.
    /// </param>
    /// <param name="componentId">
    /// The component, used if the action has no tool, or <c>null</c>.
    /// </param>
    /// <returns>
    /// The tool name, or <c>null</c> if none is bound.
    /// </returns>
    /// <seealso cref="A2UiSurfaceViewModel"/>
    public string? ResolveBoundToolName(string? actionId, string? componentId = null)
    {
        if (!string.IsNullOrEmpty(actionId) && _boundToolsByAction.TryGetValue(actionId, out var tool))
            return tool;
        if (!string.IsNullOrEmpty(componentId) && _boundToolsByComponent.TryGetValue(componentId, out var compTool))
            return compTool;
        return null;
    }

    /// <summary>
    /// Gets a component.
    /// </summary>
    /// <param name="componentId">
    /// The component identifier.
    /// </param>
    /// <returns>
    /// The component, or <c>null</c> if it does not exist.
    /// </returns>
    /// <seealso cref="A2UiSurfaceViewModel"/>
    /// <seealso cref="A2UiComponentNode"/>
    public A2UiComponentNode? GetComponent(string componentId) =>
        _components.FirstOrDefault(c => string.Equals(c.Id, componentId, StringComparison.Ordinal));

    /// <summary>
    /// Gets the column names of a table component.
    /// </summary>
    /// <param name="componentId">
    /// The component identifier.
    /// </param>
    /// <returns>
    /// The column names, or an empty list.
    /// </returns>
    /// <seealso cref="A2UiSurfaceViewModel"/>
    public IReadOnlyList<string> GetColumns(string componentId)
    {
        var comp = GetComponent(componentId);
        if (comp?.RawNode is not { ValueKind: JsonValueKind.Object } raw)
            return [];
        if (raw.TryGetProperty("columns", out var colsEl) && colsEl.ValueKind == JsonValueKind.Array)
        {
            return colsEl.EnumerateArray()
                .Select(c => c.ValueKind == JsonValueKind.String
                    ? c.GetString() ?? ""
                    : c.ValueKind == JsonValueKind.Object && c.TryGetProperty("field", out var fEl)
                        ? fEl.GetString() ?? ""
                        : "")
                .Where(s => s.Length > 0)
                .ToList();
        }
        return [];
    }

    /// <summary>
    /// Gets the value a component is bound to.
    /// </summary>
    /// <param name="componentId">
    /// The component identifier.
    /// </param>
    /// <returns>
    /// The value, or <c>null</c> if the component has no binding or no value.
    /// </returns>
    /// <seealso cref="A2UiSurfaceViewModel"/>
    public JsonElement? GetComponentBoundValue(string componentId)
    {
        var comp = GetComponent(componentId);
        return !string.IsNullOrWhiteSpace(comp?.BindingPath) ? GetPointerValue(comp.BindingPath!) : null;
    }

    /// <summary>
    /// Writes a new value to the data a component is bound to.
    /// </summary>
    /// <param name="componentId">
    /// The component identifier.
    /// </param>
    /// <param name="value">
    /// The new value.
    /// </param>
    /// <returns>
    /// <c>true</c> if the value was written; <c>false</c> if the component has no binding.
    /// </returns>
    /// <seealso cref="A2UiSurfaceViewModel"/>
    public bool UpdateComponentValue(string componentId, object? value)
    {
        var comp = GetComponent(componentId);
        if (string.IsNullOrWhiteSpace(comp?.BindingPath))
            return false;
        SetPointerValue(comp.BindingPath!, value);
        return true;
    }

    /// <summary>
    /// Builds the message to send back to the agent when the user triggers an action.
    /// </summary>
    /// <param name="actionId">
    /// The action.
    /// </param>
    /// <param name="componentId">
    /// The component that triggered it.
    /// </param>
    /// <returns>
    /// A message with the version, surface identifier, action, linked tool and current data model.
    /// </returns>
    /// <seealso cref="A2UiSurfaceViewModel"/>
    public JsonElement BuildClientMessage(string actionId, string componentId)
    {
        var toolName = ResolveBoundToolName(actionId, componentId);
        var payload = new Dictionary<string, object?>
        {
            ["version"] = Version,
            ["surfaceId"] = Id,
            ["action"] = new Dictionary<string, object?>
            {
                ["id"] = actionId,
                ["surfaceId"] = Id,
                ["componentId"] = componentId,
                ["toolName"] = toolName,
            },
            ["dataModel"] = GetDataModel(),
        };
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload, JsonWireFormat.Options));
        return doc.RootElement.Clone();
    }

    /// <summary>
    /// Reads a message that a UI sent back.
    /// </summary>
    /// <param name="message">
    /// The message.
    /// </param>
    /// <param name="knownSurfaces">
    /// Surfaces to look the message up in, or <c>null</c>.
    /// </param>
    /// <returns>
    /// The surface, action and component identifiers, the updated data model if present, and the
    /// linked tool name if present.
    /// </returns>
    /// <seealso cref="A2UiSurfaceViewModel"/>
    /// <seealso cref="A2UiParsedClientMessage"/>
    public static A2UiParsedClientMessage ParseClientMessage(
        JsonElement message,
        IReadOnlyDictionary<string, A2UiSurfaceViewModel>? knownSurfaces = null)
    {
        var surfaceId = message.TryGetProperty("surfaceId", out var sEl) ? sEl.GetString() ?? "" : "";
        var actionId = "";
        var componentId = "";
        string? linkedToolName = message.TryGetProperty("linkedToolName", out var ltn) ? ltn.GetString() : null;

        if (message.TryGetProperty("action", out var actionEl) && actionEl.ValueKind == JsonValueKind.Object)
        {
            if (string.IsNullOrEmpty(surfaceId) && actionEl.TryGetProperty("surfaceId", out var asEl))
                surfaceId = asEl.GetString() ?? "";
            actionId = actionEl.TryGetProperty("id", out var idEl) && !string.IsNullOrEmpty(idEl.GetString())
                ? idEl.GetString()!
                : actionEl.TryGetProperty("actionId", out var aidEl) && !string.IsNullOrEmpty(aidEl.GetString())
                    ? aidEl.GetString()!
                    : actionEl.TryGetProperty("name", out var nameEl) && !string.IsNullOrEmpty(nameEl.GetString())
                        ? nameEl.GetString()!
                        : "";
            componentId = actionEl.TryGetProperty("componentId", out var cidEl) && !string.IsNullOrEmpty(cidEl.GetString())
                ? cidEl.GetString()!
                : actionEl.TryGetProperty("sourceComponentId", out var scidEl) && !string.IsNullOrEmpty(scidEl.GetString())
                    ? scidEl.GetString()!
                    : "";
            if (string.IsNullOrEmpty(linkedToolName))
            {
                if (actionEl.TryGetProperty("toolName", out var tnEl) && !string.IsNullOrEmpty(tnEl.GetString()))
                    linkedToolName = tnEl.GetString();
                else if (actionEl.TryGetProperty("context", out var ctxEl)
                    && ctxEl.ValueKind == JsonValueKind.Object
                    && ctxEl.TryGetProperty("toolName", out var ctxTnEl)
                    && !string.IsNullOrEmpty(ctxTnEl.GetString()))
                {
                    linkedToolName = ctxTnEl.GetString();
                }
            }
        }
        else
        {
            actionId = message.TryGetProperty("actionId", out var aidEl) && !string.IsNullOrEmpty(aidEl.GetString())
                ? aidEl.GetString()!
                : message.TryGetProperty("name", out var nameEl) && !string.IsNullOrEmpty(nameEl.GetString())
                    ? nameEl.GetString()!
                    : message.TryGetProperty("id", out var idEl) && !string.IsNullOrEmpty(idEl.GetString())
                        ? idEl.GetString()!
                        : "";
            componentId = message.TryGetProperty("componentId", out var cidEl) && !string.IsNullOrEmpty(cidEl.GetString())
                ? cidEl.GetString()!
                : message.TryGetProperty("sourceComponentId", out var scidEl) && !string.IsNullOrEmpty(scidEl.GetString())
                    ? scidEl.GetString()!
                    : "";
            if (string.IsNullOrEmpty(linkedToolName)
                && message.TryGetProperty("context", out var topCtxEl)
                && topCtxEl.ValueKind == JsonValueKind.Object
                && topCtxEl.TryGetProperty("toolName", out var topCtxTnEl)
                && !string.IsNullOrEmpty(topCtxTnEl.GetString()))
            {
                linkedToolName = topCtxTnEl.GetString();
            }
        }

        JsonElement? updatedDataModel = null;
        if (message.TryGetProperty("dataModel", out var dmEl) && dmEl.ValueKind != JsonValueKind.Null && dmEl.ValueKind != JsonValueKind.Undefined)
            updatedDataModel = dmEl.Clone();
        else if (message.TryGetProperty("updatedDataModel", out var udmEl) && udmEl.ValueKind != JsonValueKind.Null && udmEl.ValueKind != JsonValueKind.Undefined)
            updatedDataModel = udmEl.Clone();
        else if (!string.IsNullOrEmpty(surfaceId)
            && message.TryGetProperty("surfaces", out var surfacesEl)
            && surfacesEl.ValueKind == JsonValueKind.Object
            && surfacesEl.TryGetProperty(surfaceId, out var surfDmEl)
            && surfDmEl.ValueKind != JsonValueKind.Null
            && surfDmEl.ValueKind != JsonValueKind.Undefined)
        {
            updatedDataModel = surfDmEl.Clone();
        }
        else if (message.TryGetProperty("action", out var actForCtx)
            && actForCtx.ValueKind == JsonValueKind.Object
            && actForCtx.TryGetProperty("context", out var actCtxEl)
            && actCtxEl.ValueKind == JsonValueKind.Object)
        {
            updatedDataModel = actCtxEl.Clone();
        }
        else if (message.TryGetProperty("context", out var directCtxEl) && directCtxEl.ValueKind == JsonValueKind.Object)
        {
            updatedDataModel = directCtxEl.Clone();
        }

        if (knownSurfaces is not null && knownSurfaces.TryGetValue(surfaceId, out var surface))
        {
            if (string.IsNullOrEmpty(linkedToolName))
                linkedToolName = surface.ResolveBoundToolName(actionId, componentId);
            if (!updatedDataModel.HasValue)
                updatedDataModel = surface.GetDataModel();
        }

        return new A2UiParsedClientMessage(surfaceId, actionId, componentId, updatedDataModel, linkedToolName);
    }

    private void ProcessMessages(IReadOnlyList<JsonElement> messages)
    {
        foreach (var msg in messages)
        {
            var raw = msg.GetRawText();
            if (DangerousHtmlRegex.IsMatch(raw))
            {
                BlockSurface("<script>", $"Blocked raw script injection on surface '{Id}'.");
                return;
            }

            if (msg.ValueKind != JsonValueKind.Object) continue;

            if (msg.TryGetProperty("deleteSurface", out _))
            {
                IsDeleted = true;
                _components.Clear();
                continue;
            }

            if (msg.TryGetProperty("updateDataModel", out var udm) && udm.ValueKind == JsonValueKind.Object)
            {
                if (udm.TryGetProperty("dataModel", out var dm) && dm.ValueKind == JsonValueKind.Object)
                {
                    _dataModel = JsonNode.Parse(dm.GetRawText())?.AsObject() ?? [];
                }
                else if (udm.TryGetProperty("value", out var valEl))
                {
                    if (udm.TryGetProperty("path", out var pEl) && pEl.ValueKind == JsonValueKind.String && !string.IsNullOrEmpty(pEl.GetString()))
                        SetPointerValue(pEl.GetString()!, JsonSerializer.Deserialize<object>(valEl.GetRawText()));
                    else if (valEl.ValueKind == JsonValueKind.Object)
                        _dataModel = JsonNode.Parse(valEl.GetRawText())?.AsObject() ?? [];
                }
            }

            if (msg.TryGetProperty("updateComponents", out var uc)
                && uc.ValueKind == JsonValueKind.Object
                && uc.TryGetProperty("components", out var comps)
                && comps.ValueKind == JsonValueKind.Array)
            {
                foreach (var comp in comps.EnumerateArray())
                {
                    if (comp.ValueKind != JsonValueKind.Object) continue;
                    var id = comp.TryGetProperty("id", out var idEl) ? idEl.GetString() ?? "" : "";
                    var compType = comp.TryGetProperty("componentType", out var ctEl)
                        ? ctEl.GetString() ?? ""
                        : comp.TryGetProperty("component", out var v09CompEl)
                            ? v09CompEl.GetString() ?? ""
                            : "";

                    if (_palette is not null && !_palette.IsComponentAllowed(compType))
                    {
                        BlockSurface(compType, $"Blocked unapproved A2UI component '{compType}' on surface '{Id}'.");
                        return;
                    }

                    string? bindPath = null;
                    if (comp.TryGetProperty("bind", out var bindEl)
                        && bindEl.ValueKind == JsonValueKind.Object
                        && bindEl.TryGetProperty("path", out var pathEl))
                    {
                        bindPath = pathEl.GetString();
                    }
                    else
                    {
                        foreach (var prop in comp.EnumerateObject())
                        {
                            if (prop.Value.ValueKind == JsonValueKind.Object && prop.Value.TryGetProperty("path", out var flatPathEl) && flatPathEl.ValueKind == JsonValueKind.String)
                            {
                                bindPath ??= flatPathEl.GetString();
                            }
                        }
                    }

                    string? actionId = null;
                    string? toolName = null;
                    void ExtractActionFromProperty(JsonElement actEl)
                    {
                        if (actEl.ValueKind != JsonValueKind.Object) return;
                        string? aId = null;
                        string? tName = null;
                        if (actEl.TryGetProperty("event", out var evEl) && evEl.ValueKind == JsonValueKind.Object)
                        {
                            aId = evEl.TryGetProperty("name", out var evName) ? evName.GetString() : null;
                            tName = evEl.TryGetProperty("toolName", out var evTool)
                                ? evTool.GetString()
                                : evEl.TryGetProperty("context", out var evCtx) && evCtx.ValueKind == JsonValueKind.Object && evCtx.TryGetProperty("toolName", out var evCtxTool)
                                    ? evCtxTool.GetString()
                                    : aId;
                        }
                        else
                        {
                            aId = actEl.TryGetProperty("id", out var idNode)
                                ? idNode.GetString()
                                : actEl.TryGetProperty("name", out var nameNode) ? nameNode.GetString() : null;
                            tName = actEl.TryGetProperty("toolName", out var tnNode) ? tnNode.GetString() : null;
                        }
                        actionId ??= aId;
                        toolName ??= tName;
                        if (!string.IsNullOrEmpty(aId) && !string.IsNullOrEmpty(tName))
                            _boundToolsByAction[aId] = tName;
                        if (!string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(tName))
                            _boundToolsByComponent[id] = tName;
                    }

                    if (comp.TryGetProperty("action", out var primaryActEl))
                        ExtractActionFromProperty(primaryActEl);

                    foreach (var prop in comp.EnumerateObject())
                    {
                        if (prop.Name is "action" or "id" or "component" or "componentType" or "children" or "bind")
                            continue;
                        if (prop.Value.ValueKind == JsonValueKind.Object
                            && (prop.Name.StartsWith("on", StringComparison.Ordinal)
                                || prop.Name is "clicked" or "created" or "documentChange"
                                || prop.Value.TryGetProperty("event", out _)))
                        {
                            ExtractActionFromProperty(prop.Value);
                        }
                    }

                    List<string>? children = null;
                    if (comp.TryGetProperty("children", out var chEl) && chEl.ValueKind == JsonValueKind.Array)
                    {
                        children = chEl.EnumerateArray().Select(c => c.GetString() ?? "").Where(c => c.Length > 0).ToList();
                    }

                    _components.Add(new A2UiComponentNode(id, compType, bindPath, actionId, toolName, children, comp.Clone()));
                }
            }
        }
    }

    private void BlockSurface(string disallowedComponent, string reason)
    {
        _components.Clear();
        PolicyDiagnosticCard = new A2UiPolicyDiagnosticCard(Id, disallowedComponent, reason);
        GuardrailSpan = new RunSpan(RunSpanKind.Guardrail, 0, RunSpanState.Error);
        GuardrailFinding = new GuardrailFinding(
            "a2ui.catalog.whitelist",
            GuardrailCategoryKind.SchemaInvalid,
            GuardrailSeverity.High,
            GuardrailActionKind.Sanitize,
            reason);
    }
}
