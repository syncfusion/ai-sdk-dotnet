namespace Syncfusion.AI.Contract;

/// <summary>
/// Why a run ended.
/// </summary>
/// <seealso cref="FinishEvent"/>
/// <seealso cref="RunResult"/>
public enum StoppedBy
{
    /// <summary>
    /// The model answered without tool calls.
    /// </summary>
    /// <seealso cref="StoppedBy"/>
    /// <seealso cref="FinishEvent"/>
    /// <seealso cref="RunResult"/>
    Model,
    /// <summary>
    /// A stop condition was true.
    /// </summary>
    /// <seealso cref="StoppedBy"/>
    /// <seealso cref="FinishEvent"/>
    /// <seealso cref="RunResult"/>
    StopCondition,
    /// <summary>
    /// The run waits for an approval.
    /// </summary>
    /// <seealso cref="StoppedBy"/>
    /// <seealso cref="FinishEvent"/>
    /// <seealso cref="RunResult"/>
    Approval,
}
