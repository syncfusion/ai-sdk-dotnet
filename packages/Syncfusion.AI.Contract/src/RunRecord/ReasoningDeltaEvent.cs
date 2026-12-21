namespace Syncfusion.AI.Contract;

/// <summary>
/// A piece of reasoning text.
/// </summary>
/// <param name="Text">
/// The piece of reasoning.
/// </param>
/// <seealso cref="RunEvent"/>
public sealed record ReasoningDeltaEvent(string Text) : RunEvent;
