using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The history members of <see cref="SfRunner"/>.
/// </summary>
/// <seealso cref="RunOptions"/>
public sealed partial class SfRunner
{
    private async Task<IReadOnlyList<RunMessage>> LoadThreadHistoryFromStoreAsync(
        string threadId,
        string? scope,
        CancellationToken ct)
    {
        var tenantScope = _identity is not null ? new TenantScope(_identity.TenantId, _identity.UserId) : null;
        if (ThreadStore is not null)
        {
            try
            {
                var thread = await ThreadStore.GetThreadAsync(threadId, tenantScope, ct).ConfigureAwait(false);
                if (thread?.Messages is { Count: > 0 })
                    return thread.Messages;
                if (thread?.Runs is { Count: > 0 })
                    return ThreadTranscript.ExtractLatestThreadTranscript(thread.Runs);
            }
            catch
            {
                // Ignore if thread does not exist yet
            }
        }

        if (OpsStore is not null)
        {
            try
            {
                var runs = await OpsStore.QueryRunsAsync(threadId, scope, 50, ct).ConfigureAwait(false);
                if (runs.Count > 0)
                    return ThreadTranscript.ExtractLatestThreadTranscript(runs);
            }
            catch
            {
                // Ignore if store requires tenant scope not supplied
            }
        }

        return [];
    }

    private async Task PersistCompletedRunToStoreAsync(
        RunRecord completedRecord,
        IReadOnlyList<RunMessage> newTurnMessages,
        CancellationToken ct)
    {
        if (OpsStore is null && ThreadStore is null)
            return;

        if (OpsStore is not null)
        {
            try
            {
                await OpsStore.SaveRunAsync(completedRecord, ct).ConfigureAwait(false);
            }
            catch
            {
                // Best-effort run persistence
            }
        }

        if (!string.IsNullOrWhiteSpace(completedRecord.ThreadId) && ThreadStore is not null && newTurnMessages.Count > 0)
        {
            var tenantScope = new TenantScope(
                _identity?.TenantId ?? completedRecord.TenantId ?? "default",
                _identity?.UserId ?? completedRecord.UserId ?? "system");
            try
            {
                var existing = await ThreadStore.GetThreadAsync(completedRecord.ThreadId!, tenantScope, ct).ConfigureAwait(false);
                if (existing is not null)
                {
                    await ThreadStore.AppendThreadTurnAsync(completedRecord.ThreadId!, newTurnMessages, completedRecord.Id, tenantScope, ct).ConfigureAwait(false);
                }
                else
                {
                    await ThreadStore.CreateThreadAsync(new ThreadCreateRequest(
                        tenantScope.TenantId,
                        tenantScope.UserId,
                        newTurnMessages[0].Text ?? completedRecord.ThreadId!,
                        Id: completedRecord.ThreadId,
                        InitialMessages: completedRecord.Messages), ct).ConfigureAwait(false);
                }
            }
            catch
            {
                // Best-effort thread persistence
            }
        }
    }
}
