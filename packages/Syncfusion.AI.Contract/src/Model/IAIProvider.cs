namespace Syncfusion.AI.Contract;

/// <summary>
/// A model provider the runner can call. Implement it with this package and
/// <c>Syncfusion.AI.Core</c> only; a built-in
/// provider class from <c>Syncfusion.AI.Providers</c> is called exactly the same way.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="Name"/> is the key your application gives the instance. <c>SfRunner</c> looks the
/// provider up and routes by it.
/// It is case-sensitive and unique in one runner, and it is not the <see cref="Kind"/> or the <see
/// cref="ModelId"/>.
/// </para>
/// <para>
/// Per-call settings reach the provider through <see cref="ModelCallScopes"/> and the existing
/// <c>ModelCallSettings</c>.
/// Keep credentials inside the instance: the runner never reads, records or logs them.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// sealed class EchoProvider : IAIProvider
/// {
///     public string Name =&gt; "echo";
///     public string Kind =&gt; "custom";
///     public string ModelId =&gt; "echo-1";
///     public bool IsLocalOrOnPrem =&gt; true;
/// public Task&lt;ModelTurn&gt; CompleteAsync(IReadOnlyList&lt;RunMessage&gt; messages,
/// IReadOnlyList&lt;ToolDeclaration&gt; tools, CancellationToken cancellationToken) =&gt;
///         Task.FromResult(new ModelTurn(Text: messages[^1].Text));
/// }
/// </code>
/// </example>
/// <seealso cref="IStreamingAIProvider"/>
public interface IAIProvider
{
    /// <summary>
    /// Gets the name your application gave this instance. It is unique in one runner and
    /// case-sensitive.
    /// </summary>
    /// <seealso cref="IStreamingAIProvider"/>
    string Name { get; }

    /// <summary>
    /// Gets the provider type, such as <c>openai</c>, <c>ollama</c> or <c>custom</c>. It is
    /// recorded on spans.
    /// </summary>
    /// <seealso cref="IStreamingAIProvider"/>
    string Kind { get; }

    /// <summary>Gets the model this instance calls. It is recorded on spans.</summary>
    /// <seealso cref="IStreamingAIProvider"/>
    string ModelId { get; }

    /// <summary>
    /// Gets whether the model runs on the device or on premises. A run that must stay local calls
    /// only such providers.
    /// </summary>
    /// <seealso cref="IStreamingAIProvider"/>
    bool IsLocalOrOnPrem { get; }

    /// <summary>Sends the conversation and waits for the whole answer.</summary>
    /// <param name="messages">The conversation so far.</param>
    /// <param name="tools">The tools the model may call.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The model's answer.</returns>
    /// <seealso cref="IStreamingAIProvider"/>
    Task<ModelTurn> CompleteAsync(IReadOnlyList<RunMessage> messages, IReadOnlyList<ToolDeclaration> tools, CancellationToken cancellationToken);
}
