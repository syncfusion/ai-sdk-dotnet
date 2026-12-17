using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// What an instructions provider is given: the run it will serve.
/// </summary>
/// <param name="RunId">
/// The id of the run.
/// </param>
/// <param name="ThreadId">
/// The conversation the run belongs to, or <c>null</c>.
/// </param>
/// <param name="Identity">
/// The tenant identity of the runner, or <c>null</c>.
/// </param>
/// <seealso cref="SfRunner"/>
public sealed record InstructionsContext(string RunId, string? ThreadId, TenantIdentityContext? Identity);
