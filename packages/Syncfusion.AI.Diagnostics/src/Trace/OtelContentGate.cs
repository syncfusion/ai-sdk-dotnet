using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

// ============================================================================
// OpenTelemetry GenAI and cost attribution. The attribute names are in TelemetryNames
// (Syncfusion.AI.Contract).
// ============================================================================

/// <summary>
/// Decides whether message content, which can hold personal data, is added to traces.
/// </summary>
internal static class OtelContentGate
{
    /// <summary>
    /// Decides whether to capture content.
    /// </summary>
    /// <param name="globalCapture">
    /// The general setting.
    /// </param>
    /// <param name="perCallOverride">
    /// A setting for one call, or <c>null</c> to use the general setting.
    /// </param>
    /// <returns>
    /// The per-call setting if there is one; otherwise the general setting.
    /// </returns>
    public static bool ShouldCapture(bool globalCapture, bool? perCallOverride = null) =>
        perCallOverride ?? globalCapture;
}
