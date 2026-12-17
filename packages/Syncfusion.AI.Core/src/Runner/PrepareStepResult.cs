using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// What <c>PrepareStep</c> returns: changes for the coming model call. A <c>null</c> field changes
/// nothing.
/// </summary>
/// <param name="Provider">
/// The provider for this call, used instead of routing. Defaults to <c>null</c>.
/// </param>
/// <param name="ActiveTools">
/// The only tools offered on this call, by name. Defaults to <c>null</c>.
/// </param>
/// <param name="Messages">
/// The messages sent on this call instead of the history. The record keeps its own. Defaults to
/// <c>null</c>.
/// </param>
/// <param name="Instructions">
/// The system prompt of this call. Defaults to <c>null</c>.
/// </param>
/// <param name="Settings">
/// Call settings for this call, merged over the run's, including the tool choice. Defaults to
/// <c>null</c>.
/// </param>
/// <param name="RuntimeContext">
/// A new runtime context for this call and every later step. Defaults to <c>null</c>.
/// </param>
/// <param name="ToolsContext">
/// A new tools context for this call and every later step. Defaults to <c>null</c>.
/// </param>
/// <seealso cref="ToolApprovalKind"/>
public sealed record PrepareStepResult(
    IAIProvider? Provider = null,
    IReadOnlyList<string>? ActiveTools = null,
    IReadOnlyList<RunMessage>? Messages = null,
    string? Instructions = null,
    ModelCallSettings? Settings = null,
    object? RuntimeContext = null,
    IReadOnlyDictionary<string, JsonElement>? ToolsContext = null)
{
    private Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, Task<ModelTurn>>? _complete;

    private Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, IAsyncEnumerable<ModelChunk>>? _stream;

    private bool _streamResolved;

    /// <summary>
    /// The provider's model function, created once so the runner can recognise it by reference.
    /// </summary>
    internal Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, Task<ModelTurn>>? CompleteFunction =>
        _complete ??= Provider is null ? null : ProviderFunctions.CompleteOf(Provider);

    /// <summary>
    /// The provider's streaming function, or <c>null</c> when it does not stream.
    /// </summary>
    internal Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, IAsyncEnumerable<ModelChunk>>? StreamFunction
    {
        get
        {
            if (!_streamResolved)
            {
                _stream = Provider is null ? null : ProviderFunctions.StreamOf(Provider);
                _streamResolved = true;
            }
            return _stream;
        }
    }
}
