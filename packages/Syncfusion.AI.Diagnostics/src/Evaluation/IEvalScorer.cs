using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// Scores a run for one quality, such as safety or correctness.
/// </summary>
/// <seealso cref="EvalPacks"/>
public interface IEvalScorer
{
    /// <summary>
    /// Gets the scorer's identifier.
    /// </summary>
    /// <seealso cref="IEvalScorer"/>
    string ScorerId { get; }
    /// <summary>
    /// Scores a run.
    /// </summary>
    /// <param name="produced">
    /// The run to score.
    /// </param>
    /// <param name="context">
    /// Extra input, or <c>null</c>.
    /// </param>
    /// <returns>
    /// The score.
    /// </returns>
    /// <seealso cref="IEvalScorer"/>
    /// <seealso cref="EvalScoreResult"/>
    /// <seealso cref="EvalScorerContext"/>
    EvalScoreResult Score(RunRecord produced, EvalScorerContext? context = null);
}
