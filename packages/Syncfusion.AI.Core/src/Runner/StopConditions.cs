namespace Syncfusion.AI.Core;

/// <summary>
/// The built-in stop conditions.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Core;
///
/// var turns = new Queue&lt;ModelTurn&gt;([
///     new ModelTurn(ToolCalls: [new ToolCall("c1", "ping", "{}")]),
///     new ModelTurn(Text: "never reached"),
/// ]);
/// var ping = ContractTool.Create&lt;Empty, string&gt;(
///     "ping", "Pings.", (_, ct) =&gt; Task.FromResult("pong"));
/// var runner = new SfRunner(new DelegateProvider
/// {
///     Complete = (messages, tools, ct) =&gt; Task.FromResult(turns.Dequeue()),
/// })
/// {
///     Tools = [ping],
///     StopWhen = [StopConditions.IsStepCount(1)],
/// };
///
/// var result = await runner.GenerateAsync("Ping once.");
/// Console.WriteLine(result.Steps.Count); // 1
///
/// public sealed record Empty();
/// </code>
/// </example>
/// <seealso cref="StructuredUpdate"/>
public static class StopConditions
{
    /// <summary>
    /// Stops the run once it has made <paramref name="count"/> steps.
    /// </summary>
    /// <param name="count">
    /// The number of steps. At least 1.
    /// </param>
    /// <returns>
    /// The condition.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// When <paramref name="count"/> is below 1.
    /// </exception>
    /// <seealso cref="StopConditions"/>
    public static StopCondition IsStepCount(int count)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        return context => ValueTask.FromResult(context.Steps.Count == count);
    }

    /// <summary>
    /// Stops the run when the last step called one of the named tools.
    /// </summary>
    /// <param name="names">
    /// The tool names.
    /// </param>
    /// <returns>
    /// The condition.
    /// </returns>
    /// <seealso cref="StopConditions"/>
    public static StopCondition HasToolCall(params string[] names) =>
        context => ValueTask.FromResult(context.Steps.Count > 0 && context.Steps[^1].ToolCalls.Any(call => names.Contains(call.ToolName)));

    /// <summary>
    /// Never stops the run. It removes the default step limit, so the run ends only when the model
    /// stops calling tools.
    /// </summary>
    /// <returns>
    /// The condition.
    /// </returns>
    /// <seealso cref="StopConditions"/>
    public static StopCondition IsLoopFinished() => _ => ValueTask.FromResult(false);

    /// <summary>
    /// Stops the run once the total tokens used reach <paramref name="count"/>.
    /// </summary>
    /// <param name="count">
    /// The token budget. Above 0.
    /// </param>
    /// <returns>
    /// The condition.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// When <paramref name="count"/> is not above 0.
    /// </exception>
    /// <seealso cref="StopConditions"/>
    public static StopCondition IsTokenBudget(int count)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        return context => ValueTask.FromResult(context.Usage.TotalTokens >= count);
    }
}
