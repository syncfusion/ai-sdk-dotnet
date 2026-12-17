using System.Text.Json;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// What to do with a <c>{{placeholder}}</c> that has no value.
/// </summary>
/// <seealso cref="ContextPlaceholderResolver"/>
public enum ContextPlaceholderMode
{
    /// <summary>
    /// Leave the placeholder text unchanged.
    /// </summary>
    /// <seealso cref="ContextPlaceholderMode"/>
    /// <seealso cref="ContextPlaceholderResolver"/>
    KeepLiteral,
    /// <summary>
    /// Replace the placeholder with <c>[UNRESOLVED:name]</c>.
    /// </summary>
    /// <seealso cref="ContextPlaceholderMode"/>
    /// <seealso cref="ContextPlaceholderResolver"/>
    TagUnresolved,
    /// <summary>
    /// Throw <c>InvalidOperationException</c> that lists the missing names.
    /// </summary>
    /// <seealso cref="ContextPlaceholderMode"/>
    /// <seealso cref="ContextPlaceholderResolver"/>
    ThrowError,
}
