using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// One version of a procedure with its share of the traffic.
/// </summary>
/// <param name="Version">
/// The version.
/// </param>
/// <param name="Weight">
/// The weight. A weight of 0 or less drops the version.
/// </param>
/// <seealso cref="RouteInProcessEngine"/>
public sealed record RouteTrafficVariant(string Version, int Weight);
