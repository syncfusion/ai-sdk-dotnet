namespace Syncfusion.AI.Core;

/// <summary>
/// How far a streamed answer has got, which decides whether the router can still fail over.
/// </summary>
/// <seealso cref="RouteResponseValidator"/>
public enum RouteStreamProgress
{
    /// <summary>
    /// Nothing has been sent to the caller yet.
    /// </summary>
    /// <seealso cref="RouteStreamProgress"/>
    BeforeFirstByte,

    /// <summary>
    /// The first byte has been sent, so the answer cannot be replaced.
    /// </summary>
    /// <seealso cref="RouteStreamProgress"/>
    AfterFirstByte,
}
