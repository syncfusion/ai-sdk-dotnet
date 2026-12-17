using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;


namespace Syncfusion.AI.Core;

/// <summary>
/// Holds UI operations as they arrive, so they can be applied one frame at a time.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Core;
/// using System.Text.Json.Nodes;
///
/// var buffer = new A2UiStreamOperationBuffer();
/// buffer.Enqueue("""{"op":"add"}""");
/// buffer.Enqueue("""{"op":"update"}""");
/// Console.WriteLine(buffer.Count); // 2
/// Console.WriteLine(buffer.DequeueNextFrame()); // {"op":"add"}
/// </code>
/// </example>
/// <seealso cref="HitlApprovalCardBuilder"/>
public sealed class A2UiStreamOperationBuffer
{
    /// <summary>
    /// The default time between frames: 50 ms.
    /// </summary>
    /// <seealso cref="A2UiStreamOperationBuffer"/>
    public const int DefaultFrameInterval = 50;
    private readonly Queue<string> _queue = new();

    /// <summary>
    /// Adds an operation.
    /// </summary>
    /// <param name="opJson">
    /// The operation, as JSON text.
    /// </param>
    /// <seealso cref="A2UiStreamOperationBuffer"/>
    public void Enqueue(string opJson) => _queue.Enqueue(opJson);

    /// <summary>
    /// Gets the number of operations waiting.
    /// </summary>
    /// <seealso cref="A2UiStreamOperationBuffer"/>
    public int Count => _queue.Count;

    /// <summary>
    /// Takes the next operation.
    /// </summary>
    /// <returns>
    /// The operation, or <c>null</c> if none is waiting.
    /// </returns>
    /// <seealso cref="A2UiStreamOperationBuffer"/>
    public string? DequeueNextFrame() => _queue.Count > 0 ? _queue.Dequeue() : null;
}
