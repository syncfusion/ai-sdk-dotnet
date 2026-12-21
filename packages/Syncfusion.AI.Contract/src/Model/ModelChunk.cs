namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// One piece of a streamed model answer. A streaming model yields chunks while the model is
    /// answering.
    /// </summary>
    /// <remarks>
    /// A chunk with <see cref="Text"/> is shown to the user at once (one <c>text.delta</c> event).
    /// A chunk with
    /// <c>Turn</c> carries the whole assembled answer (tool calls, token counts, reasoning); a
    /// model yields it last.
    /// Without one, the runner builds the turn from the joined text.
    /// </remarks>
    /// <param name="Text">
    /// The next piece of the answer text, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="Turn">
    /// The assembled turn, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <seealso cref="ModelTurn"/>
    public sealed record ModelChunk(string? Text = null, ModelTurn? Turn = null);
}
