using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Governance;

/// <summary>
/// The usage features this package reports, from the closed list in the telemetry event card.
/// </summary>
internal static class UsageTelemetry
{
    private const string PackageName = "Syncfusion.AI.Governance";

    private static readonly string PackageVersion =
        typeof(UsageTelemetry).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "0.0.0";

    internal const string TraceRedaction = "TraceRedaction";

    /// <summary>Names the guardrail stages that are on, or <c>null</c> when none is.</summary>
    /// <param name="input">Whether input checks are on.</param>
    /// <param name="untrusted">Whether untrusted-data checks are on.</param>
    /// <param name="output">Whether output checks are on.</param>
    internal static string? Guardrails(bool input, bool untrusted, bool output)
    {
        var stages = new List<string>(3);
        if (input) stages.Add("input");
        if (untrusted) stages.Add("untrusted");
        if (output) stages.Add("output");
        return stages.Count == 0 ? null : "Guardrails:" + string.Join('+', stages);
    }

    /// <summary>Reports one feature of this package. Never throws.</summary>
    /// <param name="featureName">The feature name, or <c>null</c> to send nothing.</param>
    internal static void Track(string? featureName)
    {
        if (featureName is not null) AiSdkTelemetry.Track(PackageName, PackageVersion, featureName);
    }
}
