namespace Syncfusion.AI.Core;

/// <summary>
/// Whether the user is working with a registered control.
/// </summary>
/// <seealso cref="ContextEngine"/>
public enum ControlFocus
{
    /// <summary>
    /// The user is not working with the control.
    /// </summary>
    /// <seealso cref="ControlFocus"/>
    None,

    /// <summary>
    /// The user is working with the control. Focused controls rank higher.
    /// </summary>
    /// <seealso cref="ControlFocus"/>
    Focused,
}
