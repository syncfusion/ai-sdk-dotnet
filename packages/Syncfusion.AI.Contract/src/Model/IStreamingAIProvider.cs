namespace Syncfusion.AI.Contract;

/// <summary>
/// A <see cref="IAIProvider"/> that can stream its answer.
/// </summary>
/// <remarks>
/// The first <see cref="ModelChunk"/> you yield counts as output sent: if the stream fails after
/// it, the runner does not
/// fail over to the next provider and keeps the partial text. Yield the assembled <see
/// cref="ModelTurn"/> in the last chunk.
/// </remarks>
/// <seealso cref="IAIProvider"/>
public interface IStreamingAIProvider : IAIProvider
{
    /// <summary>Sends the conversation and streams the answer.</summary>
    /// <param name="messages">The conversation so far.</param>
    /// <param name="tools">The tools the model may call.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The answer in pieces.</returns>
    /// <seealso cref="IAIProvider"/>
    IAsyncEnumerable<ModelChunk> StreamAsync(IReadOnlyList<RunMessage> messages, IReadOnlyList<ToolDeclaration> tools, CancellationToken cancellationToken);
}
