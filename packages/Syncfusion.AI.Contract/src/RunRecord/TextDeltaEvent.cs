namespace Syncfusion.AI.Contract;

/// <summary>
/// A piece of answer text.
/// </summary>
/// <param name="Text">
/// The piece of text.
/// </param>
/// <seealso cref="RunEvent"/>
public sealed record TextDeltaEvent(string Text) : RunEvent;
