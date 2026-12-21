using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// The usage features this package reports, from the closed list in the telemetry event card.
/// </summary>
internal static class UsageTelemetry
{
    private const string PackageName = "Syncfusion.AI.Diagnostics";

    private static readonly string PackageVersion =
        typeof(UsageTelemetry).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "0.0.0";

    internal const string OtelExporter = "OtelExporter";
    internal const string EvalReplay = "EvalReplay";

    /// <summary>Reports one feature of this package. Never throws.</summary>
    /// <param name="featureName">The feature name, or <c>null</c> to send nothing.</param>
    internal static void Track(string? featureName)
    {
        if (featureName is not null) AiSdkTelemetry.Track(PackageName, PackageVersion, featureName);
    }
}
