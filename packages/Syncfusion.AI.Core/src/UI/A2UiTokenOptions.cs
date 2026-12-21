namespace Syncfusion.AI.Core;

/// <summary>
/// The host application's design tokens, for <see cref="A2UiTokenMapper"/>. A value left
/// <c>null</c> uses the default.
/// </summary>
/// <example>
/// <code>
/// var vars = A2UiTokenMapper.BuildHostBridgeVariables(new A2UiTokenOptions { PrimaryColor =
/// "#ff0000", Mode = "dark" });
/// </code>
/// </example>
/// <seealso cref="A2UiTokenMapper"/>
public sealed class A2UiTokenOptions
{
    /// <summary>
    /// The accent color, as a CSS color or a token such as <c>success</c>, or <c>null</c> for the
    /// default.
    /// </summary>
    /// <seealso cref="A2UiTokenOptions"/>
    public string? PrimaryColor { get; init; }

    /// <summary>
    /// The background of cards and panels, or <c>null</c> for the default.
    /// </summary>
    /// <seealso cref="A2UiTokenOptions"/>
    public string? SurfaceBackground { get; init; }

    /// <summary>
    /// The page background, or <c>null</c> for the default.
    /// </summary>
    /// <seealso cref="A2UiTokenOptions"/>
    public string? PageBackground { get; init; }

    /// <summary>
    /// The text color, or <c>null</c> for the default.
    /// </summary>
    /// <seealso cref="A2UiTokenOptions"/>
    public string? TextColor { get; init; }

    /// <summary>
    /// The color of secondary text, or <c>null</c> for the default.
    /// </summary>
    /// <seealso cref="A2UiTokenOptions"/>
    public string? MutedTextColor { get; init; }

    /// <summary>
    /// The border color, or <c>null</c> for the default.
    /// </summary>
    /// <seealso cref="A2UiTokenOptions"/>
    public string? BorderColor { get; init; }

    /// <summary>
    /// The CSS font family, or <c>null</c> for the default system fonts. Used by the CSS variables
    /// only.
    /// </summary>
    /// <seealso cref="A2UiTokenOptions"/>
    public string? FontFamily { get; init; }

    /// <summary>
    /// The CSS corner radius, or <c>null</c> for the default. Used by the CSS variables only.
    /// </summary>
    /// <seealso cref="A2UiTokenOptions"/>
    public string? BorderRadius { get; init; }

    /// <summary>
    /// <c>dark</c> or <c>light</c>, or <c>null</c> to choose from how dark the background is.
    /// </summary>
    /// <seealso cref="A2UiTokenOptions"/>
    public string? Mode { get; init; }
}
