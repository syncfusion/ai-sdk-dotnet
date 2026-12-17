using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Providers;

/// <summary>
/// The usage features this package reports, from the closed list in the telemetry event card.
/// </summary>
internal static class UsageTelemetry
{
    private const string PackageName = "Syncfusion.AI.Providers";

    private static readonly string PackageVersion =
        typeof(UsageTelemetry).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "0.0.0";

    private static readonly HashSet<string> KnownKinds = new(StringComparer.Ordinal)
    {
        "openai", "azure", "anthropic", "gemini", "bedrock", "ollama", "foundry-local",
    };

    /// <summary>Names a built-in provider kind, or <c>custom</c> for any other.</summary>
    /// <param name="kind">The provider kind.</param>
    internal static string Provider(string kind) => "Provider:" + (KnownKinds.Contains(kind) ? kind : "custom");

    /// <summary>Reports one feature of this package. Never throws.</summary>
    /// <param name="featureName">The feature name, or <c>null</c> to send nothing.</param>
    internal static void Track(string? featureName)
    {
        if (featureName is not null) AiSdkTelemetry.Track(PackageName, PackageVersion, featureName);
    }
}
