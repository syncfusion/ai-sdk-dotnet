using System.Collections.Concurrent;
using System.ComponentModel;

namespace Syncfusion.AI.Contract;

/// <summary>
/// Anonymous development-time usage telemetry. Each SDK package reports the
/// features it owns with <see cref="Track(string, string, string)"/>. It is not meant for
/// application code. The report goes through <c>Syncfusion.Telemetry</c>, which applies the
/// environment gate, the test-runner and design-mode skips and the de-duplication. It never throws
/// and never blocks the caller. The library call runs on the thread pool, and each feature is
/// handed over once per process. Hosts switch it off with
/// <c>Syncfusion.Telemetry.Telemetry.Disable()</c>.
/// </summary>
/// <seealso cref="Recorder"/>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class AiSdkTelemetry
{
    // Features already handed to the library in this process. The library de-duplicates too; this
    // keeps repeat calls from queuing work on the thread pool.
    private static readonly ConcurrentDictionary<(string Package, string Version, string Feature), byte> Reported = new();

    // One options object per package and version, so the library sees one instance on every call.
    private static readonly ConcurrentDictionary<(string Package, string Version), Telemetry.TelemetryOptions> Options = new();

    /// <summary>
    /// Receives every report (package name, package version, feature name) instead of
    /// <c>Syncfusion.Telemetry</c>. For tests only. <c>null</c> sends for real.
    /// </summary>
    /// <seealso cref="Track(string, string, string)"/>
    public static Action<string, string, string>? Recorder { get; set; }

    /// <summary>
    /// Tracks one usage feature of an SDK package. Each package owns the names of its features and
    /// passes its own name and version. A package outside the SDK sends nothing. Never throws.
    /// </summary>
    /// <param name="packageName">
    /// The package that owns the feature, such as <c>Syncfusion.AI.Core</c>.
    /// </param>
    /// <param name="packageVersion">
    /// The version of that package. A <c>0.0.0</c> dev build sends nothing.
    /// </param>
    /// <param name="featureName">
    /// The feature name from the closed list in the event card.
    /// </param>
    /// <seealso cref="Recorder"/>
    public static void Track(string packageName, string packageVersion, string featureName)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(featureName) || ComponentOf(packageName) is not { } component) return;
            if (Recorder is { } recorder)
            {
                recorder(packageName, packageVersion, featureName);
                return;
            }
            if (!Telemetry.Telemetry.IsTelemetryEnabled || IsDevBuildVersion(packageVersion)) return;
            var options = Options.GetOrAdd((packageName, packageVersion), factory => new Telemetry.TelemetryOptions
            {
                SdkName = "AISDK",
                SdkVersion = factory.Version,
                AssemblyName = factory.Package,
            });
            Telemetry.Telemetry.TrackFeature(featureName, Telemetry.ComponentName.AISDKNET, options);
        }
        catch
        {
            // Telemetry never affects a run.
        }
    }

    internal static AiSdkComponent? ComponentOf(string packageName) => packageName switch
    {
        "Syncfusion.AI.Core" => AiSdkComponent.Runner,
        "Syncfusion.AI.Providers" => AiSdkComponent.Providers,
        "Syncfusion.AI.Governance" => AiSdkComponent.Governance,
        "Syncfusion.AI.Diagnostics" => AiSdkComponent.Diagnostics,
        "Syncfusion.AI.Testing" => AiSdkComponent.Testing,
        _ => null,
    };

    private static bool IsDevBuildVersion(string version) => version.StartsWith("0.0.0", StringComparison.Ordinal);
}
