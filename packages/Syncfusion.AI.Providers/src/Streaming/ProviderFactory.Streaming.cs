using System.Runtime.CompilerServices;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Providers;

internal sealed partial class ProviderFactory
{
    /// <summary>
    /// Sends a streaming request and yields one chunk per piece of text as it arrives, then the
    /// assembled turn. A server that answers
    /// with one JSON body instead of a stream is read as the whole-answer path reads it, and its
    /// text is sent as one piece. The HTTP
    /// response is disposed when the caller stops reading, so cancelling closes the connection.
    /// </summary>
    private static async IAsyncEnumerable<ModelChunk> StreamAnswerAsync(
        string kind,
        string label,
        IReadOnlyList<string?> credentials,
        bool openAiFamily,
        Func<CancellationToken, Task<HttpResponseMessage>> send,
        Func<string, ModelTurn> parseWhole,
        [EnumeratorCancellation] CancellationToken ct)
    {
        using var res = await send(ct).ConfigureAwait(false);
        if (!res.IsSuccessStatusCode)
        {
            yield return new ModelChunk(Turn: await ContentFilterTurnOrThrowAsync(label, credentials, openAiFamily, res, ct).ConfigureAwait(false));
            yield break;
        }
        if (!ProviderStream.IsStreamedContentType(kind, res.Content.Headers.ContentType?.ToString()))
        {
            var whole = WithResponse(kind, parseWhole(await res.Content.ReadAsStringAsync(ct).ConfigureAwait(false)), res);
            if (!string.IsNullOrEmpty(whole.Text)) yield return new ModelChunk(Text: whole.Text);
            yield return new ModelChunk(Turn: whole);
            yield break;
        }

        // RG-10 D3: `summary: none` means no reasoning text reaches the turn or the events.
        var reasoningHidden = ModelCallScopes.CallSettings?.Reasoning?.Summary == ReasoningSummary.None;
        var reader = new ProviderStream.Reader(kind, new StreamFailures(label, credentials));
        await using var body = await res.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
        var buffer = new byte[8192];
        for (; ; )
        {
            ct.ThrowIfCancellationRequested();
            var read = await body.ReadAsync(buffer, ct).ConfigureAwait(false);
            if (read == 0) break;
            StreamActivity.Report();
            reader.Feed(buffer.AsSpan(0, read));
            foreach (var chunk in DrainPieces(reader, reasoningHidden)) yield return chunk;
        }
        ct.ThrowIfCancellationRequested();
        var streamed = reader.Finish();
        foreach (var chunk in DrainPieces(reader, reasoningHidden)) yield return chunk;
        ReasoningStreamScope.End();
        var streamedTurn = WithResponse(kind, ToModelTurn(kind, openAiFamily, streamed), res);
        yield return new ModelChunk(Turn: reasoningHidden ? streamedTurn with { Reasoning = null } : streamedTurn);
    }

    private static async Task<ModelTurn> ContentFilterTurnOrThrowAsync(string label, IReadOnlyList<string?> credentials, bool openAiFamily, HttpResponseMessage res, CancellationToken ct)
    {
        var errorBody = await res.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        if (openAiFamily && IsContentFilterHttpError((int)res.StatusCode, errorBody))
            return new ModelTurn(FailureReason: RunFailureKind.PolicyBlocked, FinishReason: FinishReason.ContentFilter);
        throw ProviderWireNormalizer.CreateHttpException(label, (int)res.StatusCode, errorBody, credentials, res.Headers.RetryAfter);
    }

    private static IEnumerable<ModelChunk> DrainPieces(ProviderStream.Reader reader, bool reasoningHidden)
    {
        while (reader.TryDrain(out var piece))
        {
            if (piece.IsText) yield return new ModelChunk(Text: piece.Text);
            else if (!reasoningHidden) ReasoningStreamScope.EmitDelta(piece.Text);
        }
    }

    /// <summary>
    /// Builds the errors a stream reader raises, with the same codes as the non-streaming path.
    /// </summary>
    private sealed class StreamFailures(string label, IReadOnlyList<string?> credentials) : IStreamFailures
    {
        public Exception ProviderError(int status, string detail) => ProviderWireNormalizer.CreateHttpException(label, status, detail, credentials);

        public Exception Malformed(string detail) => new AIException(
            $"{label} sent a stream that could not be read: {CredentialRedactor.Redact(detail, ProviderWireNormalizer.WithOptionValues(credentials))}",
            AIErrorCodes.ProviderStreamMalformed);
    }
}
