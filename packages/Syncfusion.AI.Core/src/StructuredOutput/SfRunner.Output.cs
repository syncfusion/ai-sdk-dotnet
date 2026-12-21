using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The output members of <see cref="SfRunner"/>.
/// </summary>
/// <seealso cref="RunOptions"/>
public sealed partial class SfRunner
{
    /// <summary>
    /// The run's output spec: the run's own, else the runner's, marked strict when the run or
    /// runner asked for it.
    /// </summary>
    private OutputSchema? OutputOf(RunOptions? options)
    {
        EnsureInitialized();
        var spec = options?.OutputSchema ?? _output;
        var strict = options?.IsStrictOutput ?? _strictOutput;
        return spec is not null && spec.IsStrict != strict ? spec with { IsStrict = strict } : spec;
    }

}
