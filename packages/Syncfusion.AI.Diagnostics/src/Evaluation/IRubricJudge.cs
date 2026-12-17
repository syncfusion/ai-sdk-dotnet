using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// A judge, often a language model, that answers the questions of a rubric.
/// </summary>
internal interface IRubricJudge
{
    /// <summary>
    /// Answers one question.
    /// </summary>
    /// <param name="questionId">
    /// The question.
    /// </param>
    /// <param name="instructions">
    /// The instructions for the judge.
    /// </param>
    /// <param name="stateJson">
    /// The state to judge, as JSON.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// A score from 0 to 1.
    /// </returns>
    Task<double> EvaluateQuestionAsync(string questionId, object instructions, string stateJson, CancellationToken ct = default);
}
