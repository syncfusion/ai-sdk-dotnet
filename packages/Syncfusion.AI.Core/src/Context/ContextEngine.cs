using System.Text.Json;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// Collects, masks, ranks and fits context items into a budget. Deterministic: the same items and
/// prompt
/// produce the same
/// report and fingerprint in .NET and TypeScript.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Core;
///
/// var engine = new ContextEngine { DefaultTokenBudget = 2000 };
/// using var registration = engine.RegisterItem(new ContextItem(
///     "doc-1", ContextSourceKind.Document, "Return policy",
///     Value: "Items can be returned within 30 days.", Priority: 80));
///
/// var result = await engine.ResolveForRunAsync("What is the return policy?");
/// Console.WriteLine(result.SystemContextBlock.Contains("30 days")); // True
/// </code>
/// </example>
/// <seealso cref="IContextEngine"/>
public sealed class ContextEngine : IContextEngine
{
    private const int PinnedScore = 1000;
    private const int FocusScore = 500;
    private static readonly JsonSerializerOptions RelaxedJsonOptions = new()
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };
    private static readonly System.Text.RegularExpressions.Regex WordSplitter = new("[^a-z0-9]+", System.Text.RegularExpressions.RegexOptions.Compiled);

    private readonly Dictionary<string, ContextItem> _items = new(StringComparer.Ordinal);
    private readonly Dictionary<string, PrecomputedEntry> _precomputed = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (IControlToolProvider Control, bool HasFocus)> _controls = new(StringComparer.Ordinal);

    /// <summary>
    /// Gets the token budget for a run that doesn't set its own. Defaults to 8192.
    /// </summary>
    /// <seealso cref="ContextEngine"/>
    public int DefaultTokenBudget { get; init; } = 8192;
    /// <summary>
    /// Gets the lowest score an item can have and still be included, unless it is pinned or
    /// focused. Defaults to 150.
    /// </summary>
    /// <seealso cref="ContextEngine"/>
    public int MinInclusionScore { get; init; } = 150;
    /// <summary>
    /// Gets how long to wait for an item's value factory before leaving the item out. Defaults to
    /// 250 ms.
    /// </summary>
    /// <seealso cref="ContextEngine"/>
    public TimeSpan ProviderCollectionTimeout { get; init; } = TimeSpan.FromMilliseconds(250);
    /// <summary>
    /// Gets or sets how many control tools are sent to the model right away. Tools beyond this
    /// limit are deferred, except those of focused or pinned controls.
    /// </summary>
    /// <seealso cref="ContextEngine"/>
    public int MaxEagerControlTools { get; set; } = 15;
    /// <summary>
    /// Gets or sets the store of entity facts, or <c>null</c> to skip entity facts.
    /// </summary>
    /// <seealso cref="ContextEngine"/>
    public IMemoryEntityFactStore? EntityGraph { get; set; }
    /// <summary>
    /// Gets the function that shortens conversation history to fit the remaining budget, or
    /// <c>null</c> to leave history as it is.
    /// </summary>
    /// <seealso cref="ContextEngine"/>
    public Func<IReadOnlyList<RunMessage>, int, IReadOnlyList<RunMessage>>? ConversationCompactor { get; init; }
    /// <summary>
    /// Gets or sets the function that creates embeddings for semantic ranking, or <c>null</c> to
    /// rank by words and priority only.
    /// </summary>
    /// <seealso cref="ContextEngine"/>
    public Func<IReadOnlyList<string>, CancellationToken, Task<IReadOnlyList<float[]>>>? EmbeddingGenerator { get; set; }

    /// <summary>
    /// Rough, deterministic token estimate shared by both SDKs and by the router: each CJK or
    /// emoji code point counts one token, every other UTF-16 unit a quarter token, and that part is
    /// rounded up.
    /// </summary>
    /// <param name="text">
    /// The text to estimate, or <c>null</c> for 0 tokens.
    /// </param>
    /// <seealso cref="ContextEngine"/>
    public static int EstimateTokens(string? text)
    {
        if (string.IsNullOrEmpty(text)) return 0;
        var wide = 0;
        var narrowUnits = 0;
        foreach (var rune in text.EnumerateRunes())
        {
            if (IsWide(rune.Value)) wide++;
            else narrowUnits += rune.Utf16SequenceLength;
        }
        return wide + (int)Math.Ceiling(narrowUnits / 4.0);
    }

    private static bool IsWide(int code) =>
        (code >= 0x2e80 && code <= 0x9fff) ||
        (code >= 0xac00 && code <= 0xd7af) ||
        (code >= 0xf900 && code <= 0xfaff) ||
        (code >= 0xff00 && code <= 0xffef) ||
        (code >= 0x2600 && code <= 0x27bf) ||
        (code >= 0x1f000 && code <= 0x1faff) ||
        (code >= 0x20000 && code <= 0x2ffff);

    /// <summary>
    /// Gets the estimated tokens used by all registered controls.
    /// </summary>
    /// <seealso cref="ContextEngine"/>
    public int EstimatedSelectionTokens
    {
        get
        {
            var total = 0;
            foreach (var item in _items.Values.Where(i => i.SourceKind == ContextSourceKind.Control))
            {
                if (_precomputed.TryGetValue(item.Id, out var pre))
                    total += pre.Tokens;
                else if (item.Value is not null)
                    total += EstimateTokens(JsonSerializer.Serialize(item.Value, JsonWireFormat.Options));
            }
            return total;
        }
    }

    /// <summary>
    /// Suggests prompts for a control, based on its type.
    /// </summary>
    /// <param name="snapshot">
    /// The control's snapshot.
    /// </param>
    /// <returns>
    /// Two or three short prompts that mention the control by <c>@id</c>.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="snapshot"/> is <c>null</c>.
    /// </exception>
    /// <seealso cref="ContextEngine"/>
    /// <seealso cref="ControlContextSnapshot"/>
    internal static IReadOnlyList<string> GetDynamicNudges(ControlContextSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var nudges = new List<string>();
        var typeLower = (snapshot.ControlType ?? "").ToLowerInvariant();
        if (typeLower.Contains("grid"))
        {
            nudges.Add($"Summarize visible rows in @{snapshot.ControlId}");
            nudges.Add($"Detect anomalies in @{snapshot.ControlId}");
            nudges.Add($"Filter and group @{snapshot.ControlId}");
        }
        else if (typeLower.Contains("spreadsheet"))
        {
            nudges.Add($"Write variance formula in @{snapshot.ControlId}");
            nudges.Add($"Explain formula dependencies in @{snapshot.ControlId}");
        }
        else if (typeLower.Contains("pdf") || typeLower.Contains("document"))
        {
            nudges.Add($"Extract key clauses with citations from @{snapshot.ControlId}");
            nudges.Add($"Propose PII redactions in @{snapshot.ControlId}");
        }
        else if (typeLower.Contains("gantt") || typeLower.Contains("schedule"))
        {
            nudges.Add($"Analyze critical path in @{snapshot.ControlId}");
            nudges.Add($"Simulate delay impact in @{snapshot.ControlId}");
        }
        else if (typeLower.Contains("kanban"))
        {
            nudges.Add($"Summarize WIP bottlenecks in @{snapshot.ControlId}");
            nudges.Add($"Create Kanban cards from notes in @{snapshot.ControlId}");
            nudges.Add($"Triage and move cards in @{snapshot.ControlId}");
        }
        else
        {
            nudges.Add($"Inspect @{snapshot.ControlId}");
            nudges.Add($"Summarize selection in @{snapshot.ControlId}");
        }
        return nudges;
    }

    /// <inheritdoc/>
    public IDisposable RegisterItem(ContextItem item)
    {
        _items[item.Id] = item;
        if (item.ValueFactory is null)
            _precomputed[item.Id] = Precompute(item, item.Value);
        else
            _precomputed.Remove(item.Id);

        return new Registration(() =>
        {
            _items.Remove(item.Id);
            _precomputed.Remove(item.Id);
        });
    }

    /// <inheritdoc/>
    public IDisposable RegisterControl(IControlToolProvider control) =>
        RegisterControl(control, ControlFocus.None);

    /// <summary>
    /// Returns the controls registered with this engine.
    /// </summary>
    /// <returns>
    /// The registered controls.
    /// </returns>
    /// <seealso cref="ContextEngine"/>
    public IReadOnlyList<IControlToolProvider> GetRegisteredControls() =>
        _controls.Values.Select(c => c.Control).ToList();

    /// <summary>
    /// Registers a control's state as a context item, with a focus flag and a priority.
    /// </summary>
    /// <param name="control">
    /// The control to register.
    /// </param>
    /// <param name="focus">
    /// Whether the user is working with the control. Focused controls rank higher.
    /// </param>
    /// <param name="priority">
    /// Base importance of the control. Defaults to 50.
    /// </param>
    /// <param name="fieldSensitivity">
    /// Sensitivity of individual fields in the control's state, or <c>null</c>.
    /// </param>
    /// <returns>
    /// A handle. Dispose it to remove the control.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="control"/> is <c>null</c>.
    /// </exception>
    /// <seealso cref="ContextEngine"/>
    public IDisposable RegisterControl(IControlToolProvider control, ControlFocus focus, int priority = 50, IReadOnlyDictionary<string, ContextSensitivityKind>? fieldSensitivity = null)
    {
        ArgumentNullException.ThrowIfNull(control);
        var hasFocus = focus == ControlFocus.Focused;
        var itemId = $"control:{control.ControlId}";
        _controls[control.ControlId] = (control, hasFocus);
        var reg = RegisterItem(new ContextItem(
            itemId,
            ContextSourceKind.Control,
            control.ControlId,
            Value: null,
            Priority: priority,
            FieldSensitivities: fieldSensitivity,
            HasFocus: hasFocus,
            ValueFactory: _ => new ValueTask<object?>(control.GetContextSnapshot())));
        return new Registration(() =>
        {
            _controls.Remove(control.ControlId);
            reg.Dispose();
        });
    }

    /// <inheritdoc/>
    public Task<ContextResolutionResult> ResolveForRunAsync(string userPrompt, IReadOnlyList<string>? pinnedItemIds = null, int? tokenBudgetOverride = null, CancellationToken ct = default) =>
        ResolveForRunAsync(new ContextResolutionRequest { UserPrompt = userPrompt, PinnedItemIds = pinnedItemIds, TokenBudgetOverride = tokenBudgetOverride }, ct);

    /// <inheritdoc/>
    /// <param name="userPrompt">
    /// The user's request. Items are ranked by how well they match it.
    /// </param>
    /// <param name="conversationHistory">
    /// Earlier messages of the conversation, or <c>null</c>. They are shortened to fit the budget
    /// when a compactor is set.
    /// </param>
    /// <param name="pinnedItemIds">
    /// Items that must be included, or <c>null</c>.
    /// </param>
    /// <param name="tokenBudgetOverride">
    /// The token budget for this run, or <c>null</c> to use the default budget.
    /// </param>
    /// <param name="ct">
    /// Cancels collecting the context.
    /// </param>
    public Task<ContextResolutionResult> ResolveForRunAsync(string userPrompt, IReadOnlyList<RunMessage>? conversationHistory, IReadOnlyList<string>? pinnedItemIds = null, int? tokenBudgetOverride = null, CancellationToken ct = default) =>
        ResolveForRunAsync(new ContextResolutionRequest { UserPrompt = userPrompt, ConversationHistory = conversationHistory, PinnedItemIds = pinnedItemIds, TokenBudgetOverride = tokenBudgetOverride }, ct);

    /// <summary>
    /// Builds the context for a run, including conversation history, entity facts and tools.
    /// </summary>
    /// <param name="request">
    /// The prompt, history, pinned items, budget, entity, identity and tools.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// The context, a report of what was included and trimmed, and the tools to send.
    /// </returns>
    /// <remarks>
    /// <para>The engine works in four steps:</para>
    /// <list type="number">
    /// <item><description>Collect every registered item, plus entity facts.</description></item>
    /// <item><description>Mask personal data and drop items that must not be
    /// sent.</description></item>
    /// <item><description>Rank the items by priority, focus, recent use and how well they match the
    /// prompt. Pinned items rank first.</description></item>
    /// <item><description>Add items in rank order until the token budget is full. Items below the
    /// minimum score are dropped.</description></item>
    /// </list>
    /// <para>The same items and prompt always give the same report and fingerprint, in both the
    /// .NET and TypeScript SDKs.</para>
    /// </remarks>
    /// <seealso cref="ContextEngine"/>
    /// <seealso cref="ContextResolutionResult"/>
    /// <seealso cref="ContextResolutionRequest"/>
    public async Task<ContextResolutionResult> ResolveForRunAsync(ContextResolutionRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var userPrompt = request.UserPrompt;
        var conversationHistory = request.ConversationHistory;
        var pinnedItemIds = request.PinnedItemIds;
        var tokenBudgetOverride = request.TokenBudgetOverride;
        var entityId = request.EntityId;
        var tenantIdentity = request.TenantIdentity;
        var declaredTools = request.DeclaredTools;
        var budget = tokenBudgetOverride ?? DefaultTokenBudget;
        var pinned = (pinnedItemIds ?? []).ToHashSet(StringComparer.Ordinal);
        var masked = new List<ContextAuditEntry>();
        var trimmed = new List<ContextAuditEntry>();
        var requiresLocalModel = false;

        // Stage 1 (Collect) and Stage 2 (Mask).
        var allItems = _items.Values.OrderBy(i => i.Id, StringComparer.Ordinal).ToList();

        // When EntityId is in scope and EntityGraph is available, query active entity
        // facts.
        if (!string.IsNullOrWhiteSpace(entityId) && EntityGraph is not null)
        {
            var identity = tenantIdentity ?? TenantIdentityScope.Current
                ?? new TenantIdentityContext("default", "system", new HashSet<string>(), new Dictionary<string, string>());
            var facts = await EntityGraph.GetActiveEntityFactsAsync(identity.TenantId, entityId!, identity, ct).ConfigureAwait(false);
            foreach (var fact in facts.OrderBy(f => f.FactId, StringComparer.Ordinal))
            {
                var factObj = new Dictionary<string, object?>
                {
                    ["entityId"] = fact.EntityId,
                    ["factKey"] = fact.FactKey,
                    ["factValue"] = fact.FactValue,
                    ["confidence"] = fact.Confidence,
                    ["factConflict"] = fact.HasUnresolvedConflict,
                    ["sourceAnchors"] = fact.SourceAnchors,
                };
                allItems.Add(new ContextItem(
                    $"entity:{fact.EntityId}:{fact.FactId}",
                    ContextSourceKind.UserTenant,
                    $"{fact.EntityId}.{fact.FactKey}",
                    factObj,
                    Priority: 200));
            }
        }

        var candidates = new List<Candidate>(allItems.Count);
        foreach (var item in allItems.OrderBy(i => i.Id, StringComparer.Ordinal))
        {
            if (!_precomputed.TryGetValue(item.Id, out var pre))
            {
                if (item.ValueFactory is not null)
                {
                    try
                    {
                        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                        timeoutCts.CancelAfter(ProviderCollectionTimeout);
                        var resolvedVal = await item.ValueFactory(timeoutCts.Token).AsTask().WaitAsync(ProviderCollectionTimeout, ct).ConfigureAwait(false);
                        pre = Precompute(item, resolvedVal);
                    }
                    catch
                    {
                        trimmed.Add(new ContextAuditEntry(item.Id, item.SourceKind, item.Name, 0, ContextAuditReasonKind.ProviderTimeout));
                        continue;
                    }
                }
                else
                {
                    pre = Precompute(item, item.Value);
                }
            }

            if (item.Sensitivity == ContextSensitivityKind.ExcludeFromPrompt)
            {
                masked.Add(new ContextAuditEntry(item.Id, item.SourceKind, item.Name, 0, ContextAuditReasonKind.ExcludedByPolicy, MaskedFields: [item.Name]));
                continue;
            }
            if (pre.ExcludedFields.Count > 0)
                masked.Add(new ContextAuditEntry(item.Id, item.SourceKind, item.Name, 0, ContextAuditReasonKind.ExcludedByPolicy, MaskedFields: pre.ExcludedFields));
            if (pre.MaskedFields.Count > 0)
                masked.Add(new ContextAuditEntry(item.Id, item.SourceKind, item.Name, 0, ContextAuditReasonKind.MaskedPii, MaskedFields: pre.MaskedFields));
            candidates.Add(new Candidate(item, pre.MaskedValueJson, pre.CanonicalEntryJson, pre.Tokens, pre.ItemWords));
        }

        // Stage 3 (Rank). Pinned is 1000; otherwise base + focus + recency + max(lexicalOverlap,
        // semanticSimilarity), capped at 999.
        var promptWords = ExtractWords(userPrompt);
        IReadOnlyList<float[]>? semanticVectors = null;
        var unpinnedCandidates = candidates.Where(c => !pinned.Contains(c.Item.Id)).ToList();
        if (EmbeddingGenerator is not null && !string.IsNullOrWhiteSpace(userPrompt) && unpinnedCandidates.Count > 0)
        {
            var textsToEmbed = new List<string>(unpinnedCandidates.Count + 1) { userPrompt };
            foreach (var c in unpinnedCandidates)
                textsToEmbed.Add($"{c.Item.Name} {c.Item.Description ?? ""} {c.MaskedValueJson}");
            semanticVectors = await EmbeddingGenerator(textsToEmbed, ct).ConfigureAwait(false);
        }

        var unpinnedIdx = 0;
        foreach (var candidate in candidates)
        {
            var item = candidate.Item;
            if (pinned.Contains(item.Id))
            {
                candidate.Score = PinnedScore;
                continue;
            }

            var lexicalBoost = OverlapScore(promptWords, candidate.ItemWords);
            var semanticBoost = 0;
            if (semanticVectors is not null && semanticVectors.Count > unpinnedIdx + 1)
            {
                var cos = CosineSimilarity(semanticVectors[0], semanticVectors[unpinnedIdx + 1]);
                if (cos > 0)
                    semanticBoost = (int)Math.Floor(200.0 * Math.Clamp(cos, 0.0, 1.0));
            }
            unpinnedIdx++;

            candidate.Score = Math.Min(
                999,
                item.Priority + (item.HasFocus ? FocusScore : 0) + RecencyBoost(item.LastInteractedAgo) + Math.Max(lexicalBoost, semanticBoost));
        }
        candidates = candidates
            .OrderByDescending(c => c.Score)
            .ThenBy(c => (int)c.Item.SourceKind)
            .ThenBy(c => c.Item.Id, StringComparer.Ordinal)
            .ToList();

        // Stage 4 (Fit Budget): pinned first (truncated to fit), then ranked.
        var included = new List<(Candidate Candidate, ContextAuditEntry Entry)>();
        var used = 0;
        ContextAuditEntry Audit(Candidate c, ContextAuditReasonKind reason, int? tokenCount = null) =>
            new(c.Item.Id, c.Item.SourceKind, c.Item.Name, tokenCount ?? c.Tokens, reason, c.Score);
        foreach (var candidate in candidates)
        {
            if (candidate.Score == PinnedScore)
            {
                var taken = Math.Min(candidate.Tokens, Math.Max(0, budget - used));
                used += taken;
                included.Add((candidate, Audit(candidate, ContextAuditReasonKind.PinnedMention, taken)));
            }
            else if (candidate.Score < MinInclusionScore)
                trimmed.Add(Audit(candidate, ContextAuditReasonKind.LowRelevance));
            else if (used + candidate.Tokens <= budget)
            {
                used += candidate.Tokens;
                included.Add((candidate, Audit(candidate, candidate.Item.HasFocus ? ContextAuditReasonKind.FocusedControl : ContextAuditReasonKind.RankedFit)));
            }
            else
                trimmed.Add(Audit(candidate, ContextAuditReasonKind.BudgetExceeded));
        }

        // Conversation compaction via reducer hook or default sliding-window budget
        // fit when history is provided
        IReadOnlyList<RunMessage>? compactedMessages = conversationHistory;
        if (conversationHistory is { Count: > 0 })
        {
            var remainingBudget = Math.Max(0, budget - used);
            var beforeTokens = conversationHistory.Sum(m => EstimateTokens(m.Text));
            var compactor = ConversationCompactor ?? DefaultSlidingWindowCompactor;
            var reduced = compactor(conversationHistory, remainingBudget);
            var afterTokens = reduced.Sum(m => EstimateTokens(m.Text));
            compactedMessages = reduced;
            if (afterTokens < beforeTokens)
            {
                trimmed.Add(new ContextAuditEntry(
                    "conversation:history",
                    ContextSourceKind.Conversation,
                    "ConversationHistory",
                    beforeTokens - afterTokens,
                    ContextAuditReasonKind.CompactedHistory));
            }
        }

        // Defer tools beyond MaxEagerControlTools
        var toolsToProcess = declaredTools ?? _controls.Values.SelectMany(c => c.Control.GetTools().Select(t => t.Declaration)).ToList();
        IReadOnlyList<ToolDeclaration>? effectiveTools = null;
        if (toolsToProcess.Count > 0)
        {
            if (toolsToProcess.Count > MaxEagerControlTools)
            {
                var focusedControlIds = _controls.Values.Where(c => c.HasFocus).Select(c => c.Control.ControlId).ToHashSet(StringComparer.Ordinal);
                foreach (var pId in pinned)
                {
                    if (pId.StartsWith("control:", StringComparison.Ordinal))
                        focusedControlIds.Add(pId["control:".Length..]);
                    else
                        focusedControlIds.Add(pId);
                }

                effectiveTools = toolsToProcess.Select(t =>
                {
                    if (!string.IsNullOrEmpty(t.ControlId) && !focusedControlIds.Contains(t.ControlId))
                        return t with { ShouldDeferLoading = true };
                    return t;
                }).ToList();
            }
            else
            {
                effectiveTools = toolsToProcess;
            }
        }

        // D8: an included ConfidentialLocalOnly item forces the turn onto a local model, and is
        // recorded as such.
        foreach (var (candidate, _) in included.Where(i => i.Candidate.Item.Sensitivity == ContextSensitivityKind.ConfidentialLocalOnly))
        {
            requiresLocalModel = true;
            masked.Add(new ContextAuditEntry(candidate.Item.Id, candidate.Item.SourceKind, candidate.Item.Name, candidate.Tokens, ContextAuditReasonKind.ConfidentialLocalOnly));
        }

        var fingerprintBuilder = new System.Text.StringBuilder(included.Count * 160 + 2);
        fingerprintBuilder.Append('[');
        for (var idx = 0; idx < included.Count; idx++)
        {
            if (idx > 0) fingerprintBuilder.Append(',');
            fingerprintBuilder.Append(included[idx].Candidate.CanonicalEntryJson);
        }
        fingerprintBuilder.Append(']');
        var fingerprint = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(fingerprintBuilder.ToString()))).ToLowerInvariant();
        var report = new ContextReport(budget, used, requiresLocalModel, fingerprint,
            new JsonValueList<ContextAuditEntry>(included.Select(i => i.Entry)), new JsonValueList<ContextAuditEntry>(trimmed), new JsonValueList<ContextAuditEntry>(masked));
        var block = string.Join("\n", included.Select(i => $"[{i.Candidate.Item.SourceKind}:{i.Candidate.Item.Name}] {i.Candidate.MaskedValueJson}"));
        return new ContextResolutionResult(block, fingerprint, requiresLocalModel, report, compactedMessages, effectiveTools);
    }

    private static PrecomputedEntry Precompute(ContextItem item, object? rawValue)
    {
        if (item.Sensitivity == ContextSensitivityKind.ExcludeFromPrompt)
            return new PrecomputedEntry("null", "null", 0, [], [item.Name], []);
        var node = ToNode(rawValue);
        var (value, maskedFields, excluded) = ApplyFieldSensitivity(item, node);
        var maskScalar = item.Sensitivity == ContextSensitivityKind.MaskPii && value is JsonValue scalar && (scalar.TryGetValue<string>(out _) || scalar.TryGetValue<double>(out _));
        if (maskScalar)
        {
            value = MaskLeaves(value);
            maskedFields.Add(item.Name);
        }
        var maskedValueJson = CanonicalLike(value);
        var canonicalEntryJson = JsonCanonicalizer.Canonicalize(new Dictionary<string, object?>
        {
            ["itemId"] = item.Id,
            ["sourceKind"] = item.SourceKind.ToString(),
            ["maskedValueJson"] = maskedValueJson,
        });
        var fieldNames = value is JsonObject obj ? string.Join(' ', obj.Select(p => p.Key)) : "";
        var itemWords = ExtractWords($"{item.Name} {item.Description ?? ""} {fieldNames}");
        return new PrecomputedEntry(maskedValueJson, canonicalEntryJson, EstimateTokens(maskedValueJson), maskedFields, excluded, itemWords);
    }

    private static string CanonicalLike(JsonNode? value) =>
        value is null ? "null" : value.ToJsonString(RelaxedJsonOptions);

    private static JsonNode? ToNode(object? value) => value switch
    {
        null => null,
        JsonNode node => node.DeepClone(),
        JsonElement element => JsonNode.Parse(element.GetRawText()),
        _ => JsonSerializer.SerializeToNode(value, JsonWireFormat.Options),
    };

    private static (JsonNode? Value, List<string> Masked, List<string> Excluded) ApplyFieldSensitivity(ContextItem item, JsonNode? node)
    {
        var masked = new List<string>();
        var excluded = new List<string>();
        if (node is not JsonObject source || item.FieldSensitivities is not { Count: > 0 } fields)
            return (node, masked, excluded);
        var output = new JsonObject();
        foreach (var (key, child) in source) output[key] = child?.DeepClone();
        foreach (var key in fields.Keys.OrderBy(k => k, StringComparer.Ordinal))
        {
            if (!output.ContainsKey(key)) continue;
            if (fields[key] == ContextSensitivityKind.ExcludeFromPrompt)
            {
                output.Remove(key);
                excluded.Add(key);
            }
            else if (fields[key] == ContextSensitivityKind.MaskPii)
            {
                output[key] = MaskLeaves(output[key]);
                masked.Add(key);
            }
        }
        return (output, masked, excluded);
    }

    // Masks only the PII-shaped spans of a string and keeps the text around them. The field is
    // already tagged MaskPii, so the
    // checksum checks are skipped: a shape match is masked.
    private static string MaskPiiSpans(string text)
    {
        var result = text;
        foreach (var kind in PiiDetectors.All.Select(d => d.Type).Distinct())
        {
            foreach (var pattern in PiiDetectors.GetPatterns(kind))
                result = pattern.Replace(result, match => MaskValue(match.Value));
        }
        return result;
    }

    // Masks the string leaves of a value, so an object or array keeps its shape.
    private static JsonNode? MaskLeaves(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject obj:
                var copy = new JsonObject();
                foreach (var (key, child) in obj) copy[key] = MaskLeaves(child);
                return copy;
            case JsonArray array:
                var items = new JsonArray();
                foreach (var child in array) items.Add(MaskLeaves(child));
                return items;
            case JsonValue leaf when leaf.TryGetValue<string>(out var text):
                return JsonValue.Create(MaskPiiSpans(text));
            case JsonValue number:
                var raw = number.ToJsonString();
                var maskedNumber = MaskPiiSpans(raw);
                return maskedNumber == raw ? number.DeepClone() : JsonValue.Create(maskedNumber);
            default:
                return node?.DeepClone();
        }
    }

    private static string MaskValue(string text)
    {
        var alnum = 0;
        for (var i = 0; i < text.Length; i++)
        {
            if (char.IsAsciiLetterOrDigit(text[i])) alnum++;
        }
        var seen = 0;
        var sb = new System.Text.StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            if (!char.IsAsciiLetterOrDigit(ch))
            {
                sb.Append(ch);
                continue;
            }
            seen++;
            sb.Append(alnum - seen < 4 ? ch : '*');
        }
        return sb.ToString();
    }

    private static int RecencyBoost(int? seconds) => seconds switch { null => 0, <= 30 => 150, <= 300 => 75, _ => 0 };

    private static HashSet<string> ExtractWords(string text) =>
        WordSplitter.Split(text.ToLowerInvariant())
            .Where(word => word.Length > 2)
            .ToHashSet(StringComparer.Ordinal);

    private static int OverlapScore(HashSet<string> promptWords, HashSet<string> itemWords)
    {
        if (promptWords.Count == 0 || itemWords.Count == 0) return 0;
        var shared = itemWords.Count(promptWords.Contains);
        return (int)Math.Floor(200.0 * shared / itemWords.Count);
    }

    private static double CosineSimilarity(IReadOnlyList<float>? a, IReadOnlyList<float>? b)
    {
        if (a is null || b is null || a.Count == 0 || a.Count != b.Count) return 0.0;
        double dot = 0, normA = 0, normB = 0;
        for (var i = 0; i < a.Count; i++)
        {
            dot += a[i] * b[i];
            normA += a[i] * a[i];
            normB += b[i] * b[i];
        }
        return normA == 0 || normB == 0 ? 0.0 : dot / (Math.Sqrt(normA) * Math.Sqrt(normB));
    }

    private static IReadOnlyList<RunMessage> DefaultSlidingWindowCompactor(IReadOnlyList<RunMessage> history, int remainingBudgetTokens)
    {
        if (history is null || history.Count == 0)
            return [];
        var totalTokens = history.Sum(m => EstimateTokens(m.Text));
        if (totalTokens <= remainingBudgetTokens)
            return history;

        var kept = new List<RunMessage>();
        var used = 0;
        for (var i = history.Count - 1; i >= 0; i--)
        {
            var msg = history[i];
            var msgTokens = EstimateTokens(msg.Text);
            if (used + msgTokens <= remainingBudgetTokens)
            {
                kept.Insert(0, msg);
                used += msgTokens;
            }
            else
            {
                break;
            }
        }

        while (kept.Count > 0 && kept[0].Role != RunMessageKind.User)
            kept.RemoveAt(0);
        return kept;
    }

    private sealed record PrecomputedEntry(
        string MaskedValueJson,
        string CanonicalEntryJson,
        int Tokens,
        IReadOnlyList<string> MaskedFields,
        IReadOnlyList<string> ExcludedFields,
        HashSet<string> ItemWords);

    private sealed class Candidate(ContextItem item, string maskedValueJson, string canonicalEntryJson, int tokens, HashSet<string> itemWords)
    {
        public ContextItem Item { get; } = item;
        public string MaskedValueJson { get; } = maskedValueJson;
        public string CanonicalEntryJson { get; } = canonicalEntryJson;
        public int Tokens { get; } = tokens;
        public HashSet<string> ItemWords { get; } = itemWords;
        public double Score { get; set; }
    }

    private sealed class Registration(Action dispose) : IDisposable
    {
        public void Dispose() => dispose();
    }
}
