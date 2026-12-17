namespace Syncfusion.AI.Contract;

/// <summary>
/// One event of <c>FullStream</c>. Switch on the sealed subtype.
/// </summary>
/// <seealso cref="StartEvent"/>
/// <seealso cref="StartStepEvent"/>
/// <seealso cref="TextDeltaEvent"/>
public abstract record RunEvent
{
    internal RunEvent() { }
}
