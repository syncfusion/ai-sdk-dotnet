using System.Runtime.CompilerServices;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// A provider built from functions, for tests, scripted models and examples. It is not a network
/// provider: you supply the code that answers.
/// </summary>
/// <remarks>
/// <see cref="Complete"/> is required. Set <see cref="Stream"/> to make the runner stream live.
/// When <see cref="Stream"/> is not set, a direct call to <see cref="StreamAsync"/> calls
/// <see cref="Complete"/> and yields its text and then its turn, and the runner uses
/// <see cref="Complete"/> only.
/// </remarks>
/// <example>
/// <code>
/// var provider = new DelegateProvider
/// {
///     Complete = (messages, tools, ct) =&gt; Task.FromResult(new ModelTurn(Text: "Hello")),
/// };
/// var runner = new SfRunner(provider);
/// </code>
/// </example>
/// <seealso cref="SfRunner"/>
/// 
public sealed class DelegateProvider : IStreamingAIProvider
{
    /// <summary>
    /// Gets the function that answers one model call. It receives the messages and the tool
    /// declarations and returns the whole turn.
    /// </summary>
    /// <seealso cref="Stream"/>
    public required Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, Task<ModelTurn>> Complete
    {
        get => _complete;
        init => _complete = value ?? throw new ArgumentNullException(nameof(Complete));
    }

    private Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, Task<ModelTurn>> _complete = null!;

    /// <summary>
    /// Gets the function that streams one model call, or <c>null</c> for a provider that does not
    /// stream. Default: <c>null</c>.
    /// </summary>
    /// <seealso cref="Complete"/>
    public Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, IAsyncEnumerable<ModelChunk>>? Stream { get; init; }

    /// <summary>
    /// Gets the name the runner routes by. Default: <c>delegate</c>.
    /// </summary>
    /// <seealso cref="ModelId"/>
    public string Name { get; init; } = "delegate";

    /// <summary>
    /// Gets the model identifier recorded on spans. Default: <c>delegate</c>.
    /// </summary>
    /// <seealso cref="Name"/>
    public string ModelId { get; init; } = "delegate";

    /// <summary>
    /// Gets whether the functions run on the device or on premises. Default: <c>false</c>.
    /// </summary>
    /// <seealso cref="Name"/>
    public bool IsLocalOrOnPrem { get; init; }

    /// <summary>
    /// Gets the provider type: <c>custom</c>.
    /// </summary>
    /// <seealso cref="Name"/>
    public string Kind => "custom";

    /// <inheritdoc />
    public Task<ModelTurn> CompleteAsync(IReadOnlyList<RunMessage> messages, IReadOnlyList<ToolDeclaration> tools, CancellationToken cancellationToken) =>
        Complete(messages, tools, cancellationToken);

    /// <inheritdoc />
    public async IAsyncEnumerable<ModelChunk> StreamAsync(
        IReadOnlyList<RunMessage> messages,
        IReadOnlyList<ToolDeclaration> tools,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (Stream is { } stream)
        {
            await foreach (var chunk in stream(messages, tools, cancellationToken).WithCancellation(cancellationToken).ConfigureAwait(false))
                yield return chunk;
            yield break;
        }

        var whole = await Complete(messages, tools, cancellationToken).ConfigureAwait(false);
        if (!string.IsNullOrEmpty(whole.Text)) yield return new ModelChunk(Text: whole.Text);
        yield return new ModelChunk(Turn: whole);
    }
}
