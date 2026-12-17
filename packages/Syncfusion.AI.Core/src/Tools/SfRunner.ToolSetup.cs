using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The tool setup members of <see cref="SfRunner"/>.
/// </summary>
/// <seealso cref="RunOptions"/>
public sealed partial class SfRunner
{
    /// <summary>
    /// An integer of at least 1, or <c>int.MaxValue</c> for no limit. Anything else throws.
    /// </summary>
    private static int ValidateConcurrency(int value)
    {
        if (value < 1)
            throw new ArgumentOutOfRangeException(nameof(value), value, "toolCallConcurrency must be an integer of at least 1, or int.MaxValue for no limit.");
        return value;
    }

    private static readonly System.Text.RegularExpressions.Regex ToolNamePattern = new(@"^[A-Za-z0-9_.-]{1,64}\z", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    private static readonly System.Text.RegularExpressions.Regex RunToolName = new("^[A-Za-z_][A-Za-z0-9_-]{0,63}$", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    /// <summary>
    /// RG-13 D4: the SHA-256 of the canonical JSON of what approval depends on: name, description,
    /// schema, kind and the approval flag. A <c>RequiresApprovalWhen</c> function counts as
    /// <c>"function"</c>.
    /// </summary>
    private static string HashRunTool(ToolDeclaration declaration)
    {
        using var schema = ToolSchemaChecks.ParseSchemaDocument(declaration.InputSchemaJson);
        return JsonCanonicalizer.ComputeSha256(new
        {
            name = declaration.Name,
            description = declaration.Description,
            inputSchema = schema.RootElement.Clone(),
            kind = declaration.Kind,
            needsApproval = declaration.RequiresApprovalWhen is not null ? (object)"function" : declaration.RequiresApproval,
        });
    }

    /// <summary>
    /// RG-13: gives a run the runner's tools plus its own. A clash or a name a provider could
    /// refuse throws before the run starts.
    /// </summary>
    private void BindRunTools(RunState run, IReadOnlyList<RunnerTool>? extra)
    {
        run.Tools = new Dictionary<string, (ToolDeclaration Declaration, Func<string, CancellationToken, Task<string>> Handler)>(_tools, StringComparer.Ordinal);
        if (extra is not { Count: > 0 }) return;
        var hashes = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var item in extra)
        {
            var name = item.Declaration.Name;
            if (!RunToolName.IsMatch(name) || name is "__proto__" or "constructor" or "prototype")
                throw new ArgumentException($"Tool '{name}' has a name that providers may refuse: use 1 to 64 letters, digits, '_' or '-', starting with a letter or '_'.", nameof(extra));
            if (run.Tools.ContainsKey(name))
                throw new AIException($"Tool '{name}' is registered more than once.", AIErrorCodes.ToolDuplicateName);
            using var parsed = ToolSchemaChecks.ParseSchemaDocument(item.Declaration.InputSchemaJson);
            ToolSchemaChecks.AssertToolSchema($"Tool '{name}'", parsed.RootElement, ToolSchemaKeywordMode.Reject);
            ToolSchemaChecks.AssertInputExamples(item.Declaration, parsed.RootElement);
            run.Tools[name] = (item.Declaration, item.Handler);
            hashes[name] = HashRunTool(item.Declaration);
        }
        run.RunToolHashes = hashes;
    }

    /// <summary>
    /// RG-13 D4: a resume passes the per-run tools again, unchanged. Throws before anything runs.
    /// </summary>
    private static void UseResumedRunTools(RunState run, IReadOnlyList<RunnerTool>? supplied)
    {
        if (run.RunToolHashes is not { } stored) return;
        var byName = (supplied ?? []).ToDictionary(item => item.Declaration.Name, StringComparer.Ordinal);
        foreach (var (name, hash) in stored)
        {
            if (!byName.TryGetValue(name, out var item))
                throw new InvalidOperationException($"Tool '{name}' was supplied for this run; pass it again in resume options");
            if (!string.Equals(HashRunTool(item.Declaration), hash, StringComparison.Ordinal))
                throw new InvalidOperationException($"Tool '{name}' changed since the run paused; approval does not carry over");
        }
        foreach (var name in stored.Keys) run.Tools[name] = (byName[name].Declaration, byName[name].Handler);
    }

    private static JsonElement? ParseInput(string inputJson)
    {
        if (string.IsNullOrWhiteSpace(inputJson)) return null;
        // Malformed arguments are not an exception here; the input gate reports them as a
        // violation.
        try
        {
            using var document = JsonDocument.Parse(inputJson);
            return document.RootElement.Clone();
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private async Task<IReadOnlyList<ToolDeclaration>> DeclarationsAsync(RunState run, CancellationToken cancellationToken)
    {
        IReadOnlyList<ToolDeclaration> declared = run.Tools.Values.Select(tool => tool.Declaration).ToList();
        if (_authorization is not null && _identity is not null)
            declared = await _authorization.FilterVisibleToolsAsync(declared, _identity, cancellationToken).ConfigureAwait(false);
        // R7.10: an inactive tool is not offered, and a call to it is handled like a call to an
        // unknown tool.
        var active = run.StepOverride?.ActiveTools ?? run.ActiveTools;
        if (active is not null)
            declared = declared.Where(d => active.Contains(d.Name)).ToList();
        run.Visible = declared.Select(d => d.Name).ToHashSet(StringComparer.Ordinal);
        return declared;
    }
}
