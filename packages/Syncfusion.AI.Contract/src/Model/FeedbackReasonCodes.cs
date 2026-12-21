namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// Canonical feedback reason chips defined by the Agent Contract.
    /// </summary>
    /// <seealso cref="RunnerTool"/>
    public static class FeedbackReasonCodes
    {
        /// <summary>
        /// The 5 canonical feedback reason chips defined by the Agent Contract.
        /// </summary>
        /// <seealso cref="FeedbackReasonCodes"/>
        public static readonly IReadOnlyList<string> CanonicalChips =
        [
            "Inaccurate",
            "Outdated source",
            "Missing source",
            "Wrong tool called",
            "Formatting",
        ];
    }
}
