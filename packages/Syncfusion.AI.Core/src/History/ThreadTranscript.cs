using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// Finds the last user message of a transcript and the latest transcript of a thread.
/// </summary>
internal static class ThreadTranscript
{
    internal static int FindLastUserIndex(IReadOnlyList<RunMessage> messages)
    {
        for (var i = messages.Count - 1; i >= 0; i--)
        {
            if (messages[i].Role == RunMessageKind.User)
                return i;
        }
        return 0;
    }

    internal static IReadOnlyList<RunMessage> ExtractLatestThreadTranscript(IReadOnlyList<RunRecord> runs)
    {
        var completed = runs
            .Where(r => r.Status == RunStatus.Completed && r.Messages.Count > 0)
            .OrderBy(r => r.StartedAt, StringComparer.Ordinal)
            .ToList();
        if (completed.Count == 0)
            return [];
        var longest = completed.OrderByDescending(r => r.Messages.Count).First();
        if (longest.Messages.Count >= completed.Sum(r => r.Messages.Count))
            return longest.Messages;
        return completed.SelectMany(r => r.Messages).ToList();
    }
}
