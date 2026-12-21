namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// Identifies the runner that produced a run.
    /// </summary>
    /// <param name="Id">
    /// Stable runner identifier, such as <c>syncfusion-runner</c>.
    /// </param>
    /// <param name="Kind">
    /// The runner family.
    /// </param>
    /// <seealso cref="RunnerKind"/>
    /// <seealso cref="RunRecord"/>
    public sealed record RunnerIdentity(string Id, RunnerKind Kind);
}
