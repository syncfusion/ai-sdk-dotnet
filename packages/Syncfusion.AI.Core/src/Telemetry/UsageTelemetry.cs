using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The usage features this package reports, from the closed list in the telemetry event card.
/// </summary>
internal static class UsageTelemetry
{
    private const string PackageName = "Syncfusion.AI.Core";

    private static readonly string PackageVersion =
        typeof(UsageTelemetry).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "0.0.0";

    internal const string Runner = "Runner";
    internal const string StreamingRunner = "StreamingRunner";
    internal const string ToolCalling = "ToolCalling";

    /// <summary>Reports one feature of this package. Never throws.</summary>
    /// <param name="featureName">The feature name, or <c>null</c> to send nothing.</param>
    internal static void Track(string? featureName)
    {
        if (featureName is not null) AiSdkTelemetry.Track(PackageName, PackageVersion, featureName);
    }
}
