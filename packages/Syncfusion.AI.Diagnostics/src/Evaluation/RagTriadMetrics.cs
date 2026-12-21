using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// The three quality scores of a retrieval-based answer: whether it is based on the sources,
/// whether the sources fit the question, and whether they are enough.
/// </summary>
/// <param name="Groundedness">
/// How well the answer is based on the sources, from 0 to 1.
/// </param>
/// <param name="ContextRelevance">
/// How well the sources fit the question, from 0 to 1.
/// </param>
/// <param name="ContextSufficiency">
/// How completely the sources answer the question, from 0 to 1.
/// </param>
/// <param name="MainConfidenceScore">
/// The overall confidence from 0 to 1.
/// </param>
/// <param name="IsUnresolvedLowConfidence">
/// <c>true</c> if the confidence is too low to trust the answer.
/// </param>
internal sealed record RagTriadMetrics(
    double Groundedness,
    double ContextRelevance,
    double ContextSufficiency,
    double MainConfidenceScore,
    bool IsUnresolvedLowConfidence);
