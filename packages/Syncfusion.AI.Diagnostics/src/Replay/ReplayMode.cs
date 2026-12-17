using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// How a recorded run is used.
/// </summary>
/// <seealso cref="ReplayController"/>
public enum ReplayMode
{
    /// <summary>
    /// Always call the live runner and keep the result.
    /// </summary>
    /// <seealso cref="ReplayMode"/>
    /// <seealso cref="ReplayController"/>
    Record,
    /// <summary>
    /// Use only recorded runs. A missing run is an error.
    /// </summary>
    /// <seealso cref="ReplayMode"/>
    /// <seealso cref="ReplayController"/>
    Replay,
    /// <summary>
    /// Use a recorded run when there is one; otherwise call the live runner and keep the result.
    /// </summary>
    /// <seealso cref="ReplayMode"/>
    /// <seealso cref="ReplayController"/>
    RecordOrReplay,
}
