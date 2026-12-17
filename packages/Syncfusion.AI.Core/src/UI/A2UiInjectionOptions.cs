namespace Syncfusion.AI.Core;

/// <summary>
/// Where a UI error came from, for <see cref="A2UiGuardrailInjection.Inject"/>.
/// </summary>
/// <example>
/// <code>
/// var settings = new A2UiInjectionOptions { SurfaceId = "main", Component = "Grid" };
/// </code>
/// </example>
/// <seealso cref="A2UiGuardrailInjection"/>
public sealed class A2UiInjectionOptions
{
    /// <summary>
    /// The surface. Defaults to <c>default-surface</c>.
    /// </summary>
    /// <seealso cref="A2UiInjectionOptions"/>
    public string SurfaceId { get; init; } = "default-surface";

    /// <summary>
    /// The component stack from the UI framework, or <c>null</c>.
    /// </summary>
    /// <seealso cref="A2UiInjectionOptions"/>
    public string? ComponentStack { get; init; }

    /// <summary>
    /// The component that failed, or <c>null</c> to use the disallowed component type.
    /// </summary>
    /// <seealso cref="A2UiInjectionOptions"/>
    public string? Component { get; init; }

    /// <summary>
    /// Where the error came from, or <c>null</c> for <c>schema</c> or <c>renderer</c> by error
    /// type.
    /// </summary>
    /// <seealso cref="A2UiInjectionOptions"/>
    public string? Source { get; init; }

    /// <summary>
    /// When the error happened, or <c>null</c> for now.
    /// </summary>
    /// <seealso cref="A2UiInjectionOptions"/>
    public string? Timestamp { get; init; }
}
