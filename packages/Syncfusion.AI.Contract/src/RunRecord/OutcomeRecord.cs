namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// The business outcome of a run.
    /// </summary>
    /// <param name="State">
    /// How the run ended.
    /// </param>
    /// <param name="QualityScore">
    /// Optional quality rating, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <seealso cref="OutcomeKind"/>
    public sealed record OutcomeRecord(OutcomeKind State, double? QualityScore = null);
}
