using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;


namespace Syncfusion.AI.Core;

/// <summary>
/// Maps the seven A2UI themes to CSS tokens, resolves color tokens safely, and bridges host theme
/// CSS variables.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Core;
/// using System.Text.Json.Nodes;
///
/// Console.WriteLine(A2UiTokenMapper.ResolveColorToken("primary")); // #2563eb
/// Console.WriteLine(A2UiTokenMapper.ResolveColorToken("primary", "dark")); // #60a5fa
/// var unsafeValue = A2UiTokenMapper.ResolveColorToken("red; background:url(x)");
/// Console.WriteLine(unsafeValue is null); // True
/// </code>
/// </example>
/// <seealso cref="A2UiReplySplitter"/>
public static class A2UiTokenMapper
{
    /// <summary>
    /// The CSS file for each supported theme: tailwind, bootstrap5.3, fluent2, material3, shadcn,
    /// highcontrast and fluent.
    /// </summary>
    /// <seealso cref="A2UiTokenMapper"/>
    public static readonly IReadOnlyDictionary<string, string> ThemeCssFiles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["tailwind"] = "tailwind.css",
        ["bootstrap5.3"] = "bootstrap5.3.css",
        ["fluent2"] = "fluent2.css",
        ["material3"] = "material3.css",
        ["shadcn"] = "shadcn.css",
        ["highcontrast"] = "highcontrast.css",
        ["fluent"] = "fluent.css",
    };

    /// <summary>
    /// Checks a color value and returns it only if it is safe to use in CSS.
    /// </summary>
    /// <param name="value">
    /// The color, such as <c>#336699</c> or a theme token, or <c>null</c>.
    /// </param>
    /// <param name="themeMode">
    /// The theme mode. Defaults to <c>light</c>.
    /// </param>
    /// <returns>
    /// The color, or <c>null</c> if the value is empty or could carry code, such as <c>url(...)</c>
    /// or a semicolon.
    /// </returns>
    /// <seealso cref="A2UiTokenMapper"/>
    public static string? ResolveColorToken(string? value, string themeMode = "light")
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var v = value.Trim();
        if (v.Contains(';') || v.Contains("url(", StringComparison.OrdinalIgnoreCase) || v.Contains("expression(", StringComparison.OrdinalIgnoreCase))
            return null;

        if (v.StartsWith('#') || v.StartsWith("rgb(", StringComparison.OrdinalIgnoreCase) || v.StartsWith("hsl(", StringComparison.OrdinalIgnoreCase))
            return v;

        var isDark = string.Equals(themeMode, "dark", StringComparison.OrdinalIgnoreCase);
        return v.ToLowerInvariant() switch
        {
            "primary" => isDark ? "#60a5fa" : "#2563eb",
            "success" => isDark ? "#34d399" : "#16a34a",
            "warning" => isDark ? "#fbbf24" : "#d97706",
            "danger" or "error" => isDark ? "#f87171" : "#dc2626",
            _ => v,
        };
    }

    /// <summary>
    /// Parses a CSS color (<c>#rgb</c>, <c>#rrggbb</c>, <c>rgb(r, g, b)</c>, or <c>r, g, b</c>)
    /// into an RGB tuple (<c>0..255</c>).
    /// </summary>
    /// <param name="color">
    /// The color, or <c>null</c>.
    /// </param>
    /// <seealso cref="A2UiTokenMapper"/>
    /// <seealso cref="A2UiRgbTuple"/>
    public static A2UiRgbTuple? ParseRgbTuple(string? color) =>
        ParseRgbValues(color) is { } rgb ? new A2UiRgbTuple(rgb.R, rgb.G, rgb.B) : null;

    private static (int R, int G, int B)? ParseRgbValues(string? color)
    {
        if (string.IsNullOrWhiteSpace(color)) return null;
        var s = color.Trim();
        if (s.StartsWith('#'))
        {
            var hex = s[1..];
            if (hex.Length == 6 &&
                int.TryParse(hex[..2], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var r6) &&
                int.TryParse(hex[2..4], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var g6) &&
                int.TryParse(hex[4..6], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var b6))
            {
                return (r6, g6, b6);
            }
            if (hex.Length == 3 &&
                int.TryParse($"{hex[0]}{hex[0]}", NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var r3) &&
                int.TryParse($"{hex[1]}{hex[1]}", NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var g3) &&
                int.TryParse($"{hex[2]}{hex[2]}", NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var b3))
            {
                return (r3, g3, b3);
            }
        }

        var cleaned = s.StartsWith("rgba(", StringComparison.OrdinalIgnoreCase)
            ? s[5..].TrimEnd(')')
            : s.StartsWith("rgb(", StringComparison.OrdinalIgnoreCase)
                ? s[4..].TrimEnd(')')
                : s;
        var parts = cleaned.Split([',', ' '], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length >= 3 &&
            int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var r) &&
            int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var g) &&
            int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var b))
        {
            return (Math.Clamp(r, 0, 255), Math.Clamp(g, 0, 255), Math.Clamp(b, 0, 255));
        }

        return null;
    }

    /// <summary>
    /// Builds a dictionary of CSS custom properties (<c>--color-sf-*</c> and <c>--sf-a2ui-*</c>)
    /// that bridge the host
    /// application's design tokens onto Syncfusion Blazor / EJ2 themes (<c>fluent2.css</c>,
    /// <c>tailwind.css</c>, <c>material3.css</c>).
    /// </summary>
    /// <param name="settings">
    /// The host's colors, font, radius and mode, or <c>null</c> for the defaults.
    /// </param>
    /// <seealso cref="A2UiTokenMapper"/>
    /// <seealso cref="A2UiTokenOptions"/>
    public static IReadOnlyDictionary<string, string> BuildHostBridgeVariables(A2UiTokenOptions? settings = null)
    {
        var primaryColor = settings?.PrimaryColor;
        var surfaceBackground = settings?.SurfaceBackground;
        var pageBackground = settings?.PageBackground;
        var textColor = settings?.TextColor;
        var mutedTextColor = settings?.MutedTextColor;
        var borderColor = settings?.BorderColor;
        var fontFamily = settings?.FontFamily;
        var borderRadius = settings?.BorderRadius;
        var mode = settings?.Mode;
        var surfaceCandidate = surfaceBackground ?? pageBackground;
        var surfaceTuple = ParseRgbValues(surfaceCandidate);
        var isDark = string.Equals(mode, "dark", StringComparison.OrdinalIgnoreCase) ||
                     (!string.Equals(mode, "light", StringComparison.OrdinalIgnoreCase) &&
                      surfaceTuple is { } st && RelativeLuminance(st) < 0.25);

        var resolvedMode = isDark ? "dark" : "light";
        var primary = ResolveColorToken(primaryColor, resolvedMode) ?? (isDark ? "#6366f1" : "#4f46e5");
        var primaryRgb = ParseRgbValues(primary) ?? (isDark ? (99, 102, 241) : (79, 70, 229));
        var hoverRgb = MixRgb(primaryRgb, isDark ? (255, 255, 255) : (0, 0, 0), 0.16);
        var primaryHover = RgbToHex(hoverRgb);

        var surface = ResolveColorToken(surfaceBackground, resolvedMode) ?? (isDark ? "#1e293b" : "#ffffff");
        var pageBg = ResolveColorToken(pageBackground, resolvedMode) ?? (isDark ? "#0f172a" : "#f8fafc");
        var text = ResolveColorToken(textColor, resolvedMode) ?? (isDark ? "#f8fafc" : "#0f172a");
        var muted = ResolveColorToken(mutedTextColor, resolvedMode) ?? (isDark ? "#94a3b8" : "#64748b");
        var border = ResolveColorToken(borderColor, resolvedMode) ?? (isDark ? "#334155" : "#e2e8f0");
        var font = SanitizeCssValue(fontFamily, "Inter, -apple-system, BlinkMacSystemFont, \"Segoe UI\", Roboto, sans-serif");
        var radius = SanitizeCssValue(borderRadius, "10px");

        var surfRgb = ParseRgbValues(surface) ?? (isDark ? (30, 41, 59) : (255, 255, 255));
        var pageRgb = ParseRgbValues(pageBg) ?? (isDark ? (15, 23, 42) : (248, 250, 252));
        var txtRgb = ParseRgbValues(text) ?? (isDark ? (248, 250, 252) : (15, 23, 42));
        var mutRgb = ParseRgbValues(muted) ?? (isDark ? (148, 163, 184) : (100, 116, 139));
        var brdRgb = ParseRgbValues(border) ?? (isDark ? (51, 65, 85) : (226, 232, 240));

        var tintBgRgb = MixRgb(surfRgb, primaryRgb, isDark ? 0.22 : 0.09);
        var tintBorderRgb = MixRgb(brdRgb, primaryRgb, isDark ? 0.45 : 0.32);
        var altRowRgb = MixRgb(surfRgb, pageRgb, 0.55);
        var hoverRowRgb = MixRgb(surfRgb, primaryRgb, isDark ? 0.16 : 0.06);

        static string Fmt((int R, int G, int B) t) => $"{t.R}, {t.G}, {t.B}";

        return new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["--sf-a2ui-mode"] = resolvedMode,
            ["--sf-a2ui-primary"] = primary,
            ["--sf-a2ui-primary-hover"] = primaryHover,
            ["--sf-a2ui-primary-rgb"] = Fmt(primaryRgb),
            ["--sf-a2ui-primary-tint"] = RgbToHex(tintBgRgb),
            ["--sf-a2ui-primary-border"] = RgbToHex(tintBorderRgb),
            ["--sf-a2ui-surface"] = surface,
            ["--sf-a2ui-page-bg"] = pageBg,
            ["--sf-a2ui-alt-row"] = RgbToHex(altRowRgb),
            ["--sf-a2ui-hover-row"] = RgbToHex(hoverRowRgb),
            ["--sf-a2ui-text"] = text,
            ["--sf-a2ui-muted"] = muted,
            ["--sf-a2ui-border"] = border,
            ["--sf-a2ui-font"] = font,
            ["--sf-a2ui-radius"] = radius,
            ["--color-sf-primary"] = Fmt(primaryRgb),
            ["--color-sf-primary-bg-color-hover"] = Fmt(hoverRgb),
            ["--color-sf-primary-bg-color-pressed"] = Fmt(hoverRgb),
            ["--color-sf-primary-text-color"] = "255, 255, 255",
            ["--color-sf-content-bg-color"] = Fmt(surfRgb),
            ["--color-sf-content-bg-color-alt1"] = Fmt(altRowRgb),
            ["--color-sf-content-bg-color-alt2"] = Fmt(pageRgb),
            ["--color-sf-content-bg-color-hover"] = Fmt(hoverRowRgb),
            ["--color-sf-content-text-color"] = Fmt(txtRgb),
            ["--color-sf-content-text-color-alt1"] = Fmt(mutRgb),
            ["--color-sf-content-text-color-alt2"] = Fmt(mutRgb),
            ["--color-sf-border-light"] = Fmt(brdRgb),
            ["--color-sf-border"] = Fmt(brdRgb),
            ["--font-family"] = font,
        };
    }

    /// <summary>
    /// Formats the bridged CSS variables as an inline <c>style</c> attribute string for a Blazor or
    /// HTML host container.
    /// </summary>
    /// <param name="settings">
    /// The host's colors, font, radius and mode, or <c>null</c> for the defaults.
    /// </param>
    /// <seealso cref="A2UiTokenMapper"/>
    internal static string BuildHostBridgeInlineStyle(A2UiTokenOptions? settings = null)
    {
        var vars = BuildHostBridgeVariables(settings);
        return string.Join("; ", vars.Select(kv => $"{kv.Key}: {kv.Value}"));
    }

    /// <summary>
    /// Generates a scoped CSS stylesheet that normalizes Syncfusion Blazor &amp; EJ2 controls
    /// (<c>.e-control</c>, <c>.e-card</c>,
    /// <c>.e-grid</c>, <c>.e-tab</c>, <c>.e-stepper</c>, <c>.e-btn</c>, <c>.e-input-group</c>,
    /// <c>.e-chip-list</c>, <c>.e-listview</c>)
    /// so they seamlessly inherit the host container's <c>--sf-a2ui-*</c> variables.
    /// </summary>
    /// <param name="scopeSelector">
    /// The CSS selector of the host container. The default is <c>.sf-a2ui-theme-scope</c>.
    /// </param>
    /// <seealso cref="A2UiTokenMapper"/>
    public static string BuildHostBridgeStylesheet(string scopeSelector = ".sf-a2ui-theme-scope")
    {
        var s = SanitizeCssValue(scopeSelector, ".sf-a2ui-theme-scope");
        return $$"""
{{s}}, {{s}} .e-control, {{s}} .e-widget {
  font-family: var(--sf-a2ui-font, inherit) !important;
  color: var(--sf-a2ui-text, inherit);
}
{{s}} .e-card {
  background: var(--sf-a2ui-surface) !important;
  color: var(--sf-a2ui-text) !important;
  border: 1px solid var(--sf-a2ui-border) !important;
  border-radius: var(--sf-a2ui-radius, 10px) !important;
  box-shadow: 0 1px 3px rgba(0, 0, 0, 0.04) !important;
  padding: 16px !important;
  margin-bottom: 14px !important;
}
{{s}} .e-btn.e-primary, {{s}} button.e-primary {
  background-color: var(--sf-a2ui-primary) !important;
  border-color: var(--sf-a2ui-primary) !important;
  color: #ffffff !important;
  border-radius: calc(var(--sf-a2ui-radius, 10px) - 2px) !important;
  font-weight: 600 !important;
}
{{s}} .e-grid {
  border-color: var(--sf-a2ui-border) !important;
  border-radius: var(--sf-a2ui-radius, 10px) !important;
  overflow: hidden !important;
  background: var(--sf-a2ui-surface) !important;
}
{{s}} .e-grid .e-gridheader, {{s}} .e-grid .e-headercell {
  background-color: var(--sf-a2ui-page-bg) !important;
  color: var(--sf-a2ui-muted) !important;
  border-color: var(--sf-a2ui-border) !important;
  font-weight: 600 !important;
}
{{s}} .e-grid .e-rowcell {
  background-color: var(--sf-a2ui-surface) !important;
  color: var(--sf-a2ui-text) !important;
  border-color: var(--sf-a2ui-border) !important;
}
{{s}} .e-input-group, {{s}} .e-float-input {
  background: var(--sf-a2ui-surface) !important;
  color: var(--sf-a2ui-text) !important;
  border-color: var(--sf-a2ui-border) !important;
  border-radius: calc(var(--sf-a2ui-radius, 10px) - 3px) !important;
}
""".Trim();
    }

    /// <summary>
    /// Builds native Syncfusion MAUI, WinUI, and WPF resource dictionary key/hex pairs
    /// (<c>SfPrimary</c>, <c>SfContentBackground</c>,
    /// <c>SfContentTextColor</c>, <c>SfBorderLight</c>, <c>Primary</c>,
    /// <c>CardLight</c>/<c>CardDark</c>, etc.) from the host application's theme tokens.
    /// </summary>
    /// <param name="settings">
    /// The host's colors and mode, or <c>null</c> for the defaults. The font family and radius are
    /// not used.
    /// </param>
    /// <seealso cref="A2UiTokenMapper"/>
    /// <seealso cref="A2UiTokenOptions"/>
    public static IReadOnlyDictionary<string, string> BuildNativeResourceTokens(A2UiTokenOptions? settings = null)
    {
        var vars = BuildHostBridgeVariables(settings is null ? null : new A2UiTokenOptions
        {
            PrimaryColor = settings.PrimaryColor,
            SurfaceBackground = settings.SurfaceBackground,
            PageBackground = settings.PageBackground,
            TextColor = settings.TextColor,
            MutedTextColor = settings.MutedTextColor,
            BorderColor = settings.BorderColor,
            Mode = settings.Mode,
        });
        var isDark = string.Equals(vars["--sf-a2ui-mode"], "dark", StringComparison.OrdinalIgnoreCase);
        return new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Mode"] = vars["--sf-a2ui-mode"],
            ["Primary"] = vars["--sf-a2ui-primary"],
            ["PrimaryHover"] = vars["--sf-a2ui-primary-hover"],
            ["SfPrimary"] = vars["--sf-a2ui-primary"],
            ["SfPrimaryTextColor"] = "#ffffff",
            ["SfContentBackground"] = vars["--sf-a2ui-surface"],
            ["SfSurfaceBackground"] = vars["--sf-a2ui-page-bg"],
            ["SfContentTextColor"] = vars["--sf-a2ui-text"],
            ["SfSecondaryTextColor"] = vars["--sf-a2ui-muted"],
            ["SfBorderLight"] = vars["--sf-a2ui-border"],
            [isDark ? "CardDark" : "CardLight"] = vars["--sf-a2ui-surface"],
            [isDark ? "DividerDark" : "DividerLight"] = vars["--sf-a2ui-border"],
            [isDark ? "MutedDark" : "MutedLight"] = vars["--sf-a2ui-muted"],
        };
    }

    /// <summary>
    /// Adapts an A2UI <c>UIDefinition</c>'s non-CSS canvas/SVG properties (<c>SyncfusionChart</c> /
    /// <c>SyncfusionCartesianChart</c>
    /// <c>theme</c>, <c>palettes</c>, series <c>fill</c>, and <c>SyncfusionScheduler</c> event
    /// <c>CategoryColor</c>) to the host theme across Blazor, MAUI, WinUI, WPF, and WinForms.
    /// </summary>
    /// <param name="definition">
    /// The surface to adapt.
    /// </param>
    /// <param name="primaryColor">
    /// The accent color, as a CSS color or a token such as <c>success</c>, or <c>null</c> for the
    /// default.
    /// </param>
    /// <param name="surfaceBackground">
    /// The background of cards and panels, or <c>null</c> for the default.
    /// </param>
    /// <param name="mode">
    /// <c>dark</c> or <c>light</c>, or <c>null</c> to choose from how dark the background is.
    /// </param>
    /// <seealso cref="A2UiTokenMapper"/>
    public static UIDefinition ApplyHostThemeToSurface(
        UIDefinition definition,
        string? primaryColor = null,
        string? surfaceBackground = null,
        string? mode = null)
    {
        ArgumentNullException.ThrowIfNull(definition);
        var vars = BuildHostBridgeVariables(new A2UiTokenOptions { PrimaryColor = primaryColor, SurfaceBackground = surfaceBackground, Mode = mode });
        var isDark = string.Equals(vars["--sf-a2ui-mode"], "dark", StringComparison.OrdinalIgnoreCase);
        var primaryHex = vars["--sf-a2ui-primary"];
        string[] chartPalette = isDark
            ? [primaryHex, "#38bdf8", "#34d399", "#fbbf24", "#f472b6", "#a78bfa"]
            : [primaryHex, "#0ea5e9", "#10b981", "#f59e0b", "#ec4899", "#8b5cf6"];

        var adaptedMessages = new List<JsonElement>(definition.Messages.Count);
        foreach (var msgEl in definition.Messages)
        {
            var node = JsonNode.Parse(msgEl.GetRawText());
            if (node is JsonObject msgObj &&
                msgObj["updateComponents"] is JsonObject updateComp &&
                updateComp["components"] is JsonArray comps)
            {
                foreach (var compNode in comps)
                {
                    if (compNode is not JsonObject compObj) continue;
                    var compName = compObj["component"]?.GetValue<string>() ?? compObj["componentType"]?.GetValue<string>() ?? "";
                    if (compName is "SyncfusionChart" or "SfChart" or "SyncfusionCartesianChart" or "SyncfusionPieChart")
                    {
                        compObj["theme"] = isDark ? "Fluent2Dark" : "Fluent2";
                        var palArr = new JsonArray();
                        foreach (var c in chartPalette) palArr.Add(c);
                        compObj["palettes"] = palArr;
                        if (compObj["series"] is JsonArray seriesArr)
                        {
                            for (var i = 0; i < seriesArr.Count; i++)
                            {
                                if (seriesArr[i] is JsonObject sObj)
                                {
                                    sObj["fill"] = chartPalette[i % chartPalette.Length];
                                }
                            }
                        }
                    }
                    else if (compName is "SyncfusionScheduler" or "SfSchedule" && compObj["events"] is JsonArray eventsArr)
                    {
                        for (var i = 0; i < eventsArr.Count; i++)
                        {
                            if (eventsArr[i] is JsonObject evObj)
                            {
                                evObj["CategoryColor"] = chartPalette[i % chartPalette.Length];
                            }
                        }
                    }
                }
            }
            using var doc = JsonDocument.Parse(node!.ToJsonString());
            adaptedMessages.Add(doc.RootElement.Clone());
        }

        return definition with { Messages = adaptedMessages };
    }

    private static string RgbToHex((int R, int G, int B) rgb) =>
        $"#{Math.Clamp(rgb.R, 0, 255):x2}{Math.Clamp(rgb.G, 0, 255):x2}{Math.Clamp(rgb.B, 0, 255):x2}";

    private static (int R, int G, int B) MixRgb((int R, int G, int B) a, (int R, int G, int B) b, double weightB)
    {
        var w = Math.Clamp(weightB, 0.0, 1.0);
        return (
            (int)Math.Round(a.R * (1.0 - w) + b.R * w),
            (int)Math.Round(a.G * (1.0 - w) + b.G * w),
            (int)Math.Round(a.B * (1.0 - w) + b.B * w));
    }

    private static double RelativeLuminance((int R, int G, int B) rgb)
    {
        static double Chan(int c)
        {
            var v = c / 255.0;
            return v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Chan(rgb.R) + 0.7152 * Chan(rgb.G) + 0.0722 * Chan(rgb.B);
    }

    private static string SanitizeCssValue(string? raw, string fallback)
    {
        if (string.IsNullOrWhiteSpace(raw)) return fallback;
        var trimmed = raw.Trim();
        if (trimmed.Contains(';') ||
            trimmed.Contains("url(", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Contains("expression(", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Contains("<script", StringComparison.OrdinalIgnoreCase))
        {
            return fallback;
        }
        return trimmed;
    }
}
