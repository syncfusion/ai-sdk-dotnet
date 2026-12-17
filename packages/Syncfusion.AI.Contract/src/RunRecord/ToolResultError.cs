namespace Syncfusion.AI.Contract;

/// <summary>
/// The error of a call that ended as a tool error.
/// </summary>
/// <param name="Code">
/// The error code.
/// </param>
/// <param name="Message">
/// The error message.
/// </param>
/// <seealso cref="ToolResultPayload"/>
public sealed record ToolResultError(string Code, string Message);
