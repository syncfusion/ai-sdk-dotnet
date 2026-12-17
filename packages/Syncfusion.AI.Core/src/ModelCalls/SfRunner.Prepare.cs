using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The prepare members of <see cref="SfRunner"/>.
/// </summary>
/// <seealso cref="RunOptions"/>
public sealed partial class SfRunner
{
    private async Task<bool> PrepareModelCallAsync(RunState run, CancellationToken cancellationToken)
    {
        var requiresLocalModel = false;
        if (_contextEngine is not null)
        {
            var started = _clockMs();
            var idx = run.PromptIndex;
            IReadOnlyList<RunMessage>? priorHistory = idx > 0 ? run.Messages.Take(idx).ToList() : null;
            var resolved = await _contextEngine.ResolveForRunAsync(run.Messages[idx].Text ?? "", priorHistory, _routing.PinnedItemIds, _routing.TokenBudget, cancellationToken).ConfigureAwait(false);
            if (resolved.CompactedMessages is not null)
                run.ModelHistoryPrefix = resolved.CompactedMessages;
            run.ContextBlock = resolved.SystemContextBlock;
            var report = resolved.Report;
            run.RecordSpan(new RunSpan(
                RunSpanKind.Context, run.Spans.Count, RunSpanState.Ok,
                DurationMs: Math.Max(0, _clockMs() - started),
                IncludedTokens: report.TotalTokensUsed,
                TrimmedTokens: report.TrimmedItems.Sum(item => item.TokenCount),
                MaskedCount: report.MaskedItems.Sum(item => item.MaskedFields?.Count ?? 0)));
            run.ContextReport = report;
            run.ContextFingerprint = resolved.Fingerprint;
            requiresLocalModel = resolved.RequiresLocalModel;
            if (report.MaskedItems.Count > 0)
                await EmitAuditAsync(run, ComplianceAuditEventKinds.ContextMasked, report.MaskedItems, cancellationToken: cancellationToken).ConfigureAwait(false);
        }
        if (_router is null)
        {
            run.ActiveModel = _model;
            return true;
        }

        var tenant = _identity?.TenantId ?? "default";
        var decision = _router.Route(new RouteRequest(
            tenant,
            _routing.TaskKind,
            _routing.PolicyTier,
            run.ContextReport?.TotalTokensUsed ?? 0,
            requiresLocalModel,
            run.ForceRouteToLocalModel,
            IsOffline: _routing.IsOffline));
        run.RequiresLocalModel = requiresLocalModel;
        return BindRoutedModel(run, decision, false);
    }

    private bool BindRoutedModel(RunState run, RouteDecision decision, bool releasePrevious)
    {
        var tenant = _identity?.TenantId ?? "default";
        run.LocalOnly = decision.IsLocalOnly;
        var attributes = new Dictionary<string, string>
        {
            ["sf.ai.router.policy_tier"] = decision.PolicyTier.ToString().ToLowerInvariant(),
            ["sf.ai.router.fallback_hops"] = decision.FallbackHops.ToString(System.Globalization.CultureInfo.InvariantCulture),
        };
        if (decision.IsLocalOnly) attributes["sf.ai.router.requires_local"] = "true";
        if (decision.Failure == RouteFailureKind.QuotaExceeded) attributes["sf.ai.router.quota_scope"] = tenant;

        Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, Task<ModelTurn>>? resolvedModel = _model;
        var providerUnresolvable = false;
        if (decision.IsAllowed && decision.Provider is not null)
        {
            if (_modelResolver is not null)
            {
                try
                {
                    resolvedModel = _modelResolver(decision.Provider.ProviderId);
                    if (resolvedModel is null)
                        providerUnresolvable = true;
                    else if (decision.IsLocalOnly && !IsLocalProvider(decision.Provider.ProviderId))
                        providerUnresolvable = true;
                }
                catch
                {
                    providerUnresolvable = true;
                }
            }
            else if (decision.IsLocalOnly && !_isLocalOrOnPrem)
            {
                providerUnresolvable = true;
            }
        }

        if (!decision.IsAllowed || providerUnresolvable)
        {
            run.RecordRouterSpan(new RunSpan(
                RunSpanKind.Router, run.Spans.Count, RunSpanState.Error,
                Provider: decision.Provider?.ProviderId ?? "none",
                ModelId: decision.Provider?.ModelId ?? "none",
                DurationMs: 0,
                Attributes: attributes));
            _router.ReleaseReservation(decision.ReservationId);
            run.FailureReason = decision.Failure == RouteFailureKind.QuotaExceeded ? RunFailureKind.QuotaExceeded : RunFailureKind.PolicyBlocked;
            return false;
        }
        if (releasePrevious) ReleaseActiveReservation(run);
        run.PendingRouterSpanAttributes = attributes;
        run.PendingRouterFallbackHops = decision.FallbackHops;
        run.ActiveReservationId = decision.ReservationId;
        run.Route = decision.Provider;
        run.ActiveModel = resolvedModel;
        return true;
    }

    /// <summary>
    /// Computes the developer instructions once for the run: a run string overrides, then the
    /// runner's string, then its provider.
    /// Records their hash and length (not the text) on the run. A provider that throws fails the
    /// run before any model call.
    /// </summary>
    private async Task<bool> PrepareInstructionsAsync(RunState run, CancellationToken cancellationToken)
    {
        string? text;
        try
        {
            text = run.Instructions ?? _instructions;
            if (text is null && _instructionsProvider is { } provider)
            {
                using var providerSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                var call = provider(new InstructionsContext(run.Id, run.ThreadId, _identity), providerSource.Token).AsTask();
                text = await BoundAsync(run, call, run.Timeout?.ToolMs, "The instructions function", cancellationToken, providerSource).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return false;
        }
        catch (AIException ex) when (ex.Code is AIErrorCodes.RunnerTimeout or AIErrorCodes.ToolTimeout)
        {
            run.Attributes["sf.ai.error.code"] = ex.Code;
            run.RunError = new RunError(ex.Code, ex.Message);
            run.FailureReason = RunFailureKind.Timeout;
            return false;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            if (_thrownSink.Value is { } sink) sink.Value = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex);
            run.Attributes["sf.ai.error.code"] = AIErrorCodes.RunnerInstructionsFailed;
            run.RunError = new RunError(AIErrorCodes.RunnerInstructionsFailed, "The instructions function failed.");
            run.FailureReason = RunFailureKind.ModelError;
            return false;
        }
        if (string.IsNullOrEmpty(text))
            return true;
        run.ResolvedInstructions = text;
        run.Attributes["sf.ai.instructions.sha256"] = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
        run.Attributes["sf.ai.instructions.length"] = text.Length.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return true;
    }

    /// <summary>
    /// The run's instructions (or the runner's), then the context block, joined by a blank line;
    /// empty parts are left out.
    /// </summary>
    private string? ResolveInstructions(RunState run)
    {
        var text = string.Join("\n\n", new[] { run.ResolvedInstructions, run.ContextBlock }.Where(s => !string.IsNullOrEmpty(s)));
        return text.Length == 0 ? null : text;
    }

    /// <summary>
    /// RG-12 D3: the messages a handler sees, as a copy that cannot change the run. They are the
    /// model-visible messages up to and including the
    /// turn that requested the call, then the tool results already added in the same step.
    /// Instructions are not part of them.
    /// </summary>
    private static IReadOnlyList<RunMessage> HistorySnapshot(RunState run)
    {
        // runToolAction has no model turn: the handler gets the thread history, or none, not the
        // synthetic action prompt.
        var all = run.DirectToolAction ? run.Messages.Take(run.PromptIndex).ToList() : EffectiveModelMessages(run).ToList();
        if (run.ToolStep is { } step && !run.DirectToolAction)
        {
            var added = Math.Max(0, run.Messages.Count - step.Start);
            var before = all.Take(all.Count - added).ToList();
            var after = all.Skip(all.Count - added);
            if (!step.IsRecorded) before.Add(new RunMessage(RunMessageKind.Assistant, step.Text));
            all = [.. before, .. after];
        }
        // The citation list is copied into a read-only wrapper, so a handler cannot downcast it to
        // the run's own list.
        return all.Select(m => m with { ToolInputJson = null, Citations = m.Citations is null ? null : new System.Collections.ObjectModel.ReadOnlyCollection<CitationSource>(m.Citations.ToList()) }).ToList().AsReadOnly();
    }

    private static IReadOnlyList<RunMessage> EffectiveModelMessages(RunState run)
    {
        if (run.ModelHistoryPrefix is not null && run.PromptIndex > 0)
        {
            var list = new List<RunMessage>(run.ModelHistoryPrefix.Count + (run.Messages.Count - run.PromptIndex));
            list.AddRange(run.ModelHistoryPrefix);
            for (var i = run.PromptIndex; i < run.Messages.Count; i++)
                list.Add(run.Messages[i]);
            return list;
        }
        return run.Messages;
    }
}
