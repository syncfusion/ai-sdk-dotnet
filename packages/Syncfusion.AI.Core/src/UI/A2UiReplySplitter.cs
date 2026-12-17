using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;


namespace Syncfusion.AI.Core;

/// <summary>
/// Extracts A2UI components incrementally from a stream, buffers stream operations for 50 ms, and
/// splits a reply around its &lt;a2ui-json&gt; block.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Core;
/// using System.Text.Json.Nodes;
///
/// var reply = "Here is your card. &lt;a2ui-json&gt;{\"type\":\"card\"}&lt;/a2ui-json&gt;";
/// var split = A2UiReplySplitter.SplitReply(reply);
/// Console.WriteLine(split.CleanProse); // Here is your card.
/// Console.WriteLine(split.ExtractedJson); // {"type":"card"}
/// </code>
/// </example>
/// <seealso cref="A2UiStreamOperationBuffer"/>
public static class A2UiReplySplitter
{
    private static readonly Regex A2UiTagRegex = new(@"<a2ui-json>\s*([\s\S]*?)\s*</a2ui-json>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex JsonFenceRegex = new(@"```(?:json)?\s*(\[\s*\{[\s\S]*?\}\s*\])\s*```", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>
    /// Separates the text of an answer from the UI definition inside it.
    /// </summary>
    /// <param name="text">
    /// The model's answer, or <c>null</c>.
    /// </param>
    /// <returns>
    /// The text without the UI block, and the extracted JSON, or <c>null</c> if the answer holds
    /// none.
    /// </returns>
    /// <remarks>
    /// The UI block is marked with <c>&lt;a2ui-json&gt;</c> tags, or is a fenced JSON array.
    /// </remarks>
    /// <seealso cref="A2UiReplySplitter"/>
    /// <seealso cref="A2UiReplySplit"/>
    public static A2UiReplySplit SplitReply(string? text)
    {
        if (string.IsNullOrEmpty(text)) return new A2UiReplySplit("", null);
        var tagMatch = A2UiTagRegex.Match(text);
        if (tagMatch.Success)
        {
            var clean = A2UiTagRegex.Replace(text, "").Trim();
            return new A2UiReplySplit(clean, tagMatch.Groups[1].Value.Trim());
        }

        var fenceMatch = JsonFenceRegex.Match(text);
        if (fenceMatch.Success)
        {
            var clean = JsonFenceRegex.Replace(text, "").Trim();
            return new A2UiReplySplit(clean, fenceMatch.Groups[1].Value.Trim());
        }

        return new A2UiReplySplit(text.Trim(), null);
    }

    /// <summary>
    /// Finds the components that are complete in a JSON text that is still arriving.
    /// </summary>
    /// <param name="partialJson">
    /// The JSON received so far.
    /// </param>
    /// <returns>
    /// The complete component objects, as JSON text.
    /// </returns>
    /// <seealso cref="A2UiReplySplitter"/>
    internal static IReadOnlyList<string> ExtractCompletedComponentObjects(string partialJson)
    {
        var results = new List<string>();
        if (string.IsNullOrWhiteSpace(partialJson)) return results;

        var compIdx = partialJson.IndexOf("\"components\"", StringComparison.Ordinal);
        if (compIdx < 0) return results;
        var arrStart = partialJson.IndexOf('[', compIdx);
        if (arrStart < 0) return results;

        var depth = 0;
        var objStart = -1;
        var inString = false;
        var escaped = false;
        for (var i = arrStart + 1; i < partialJson.Length; i++)
        {
            var c = partialJson[i];
            if (inString)
            {
                if (escaped) escaped = false;
                else if (c == '\\') escaped = true;
                else if (c == '"') inString = false;
                continue;
            }
            if (c == '"') inString = true;
            else if (c == '{')
            {
                if (depth == 0) objStart = i;
                depth++;
            }
            else if (c == '}')
            {
                depth--;
                if (depth == 0 && objStart >= 0)
                {
                    results.Add(partialJson[objStart..(i + 1)]);
                    objStart = -1;
                }
            }
            else if (c == ']' && depth == 0)
            {
                break;
            }
        }
        return results;
    }
}
