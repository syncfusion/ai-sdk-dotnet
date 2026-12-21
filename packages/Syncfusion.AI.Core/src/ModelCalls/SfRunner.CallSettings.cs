using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The call settings members of <see cref="SfRunner"/>.
/// </summary>
/// <seealso cref="RunOptions"/>
public sealed partial class SfRunner
{
    /// <summary>
    /// RG-09 D2: the settings of one model call. The choice applies to the first call of a run
    /// segment; <c>none</c> applies to every call.
    /// </summary>
    private static ModelCallSettings? SettingsForCall(RunState run)
    {
        var settings = run.CallSettings;
        if (settings?.ToolChoice is { } choice && (run.IsRepairCall || (choice.Kind != ToolChoiceKind.None && run.ToolChoiceUsed)))
            settings = settings with { ToolChoice = null };
        // R7.6: what PrepareStep returned applies to this call only, over the run's settings, its
        // tool choice included.
        if (run.StepOverride?.Settings is { } own)
        {
            var merged = CallSettingsRules.ResolveCallSettings(settings, own);
            return run.IsRepairCall && merged is not null ? merged with { ToolChoice = null } : merged;
        }
        return settings;
    }

}
