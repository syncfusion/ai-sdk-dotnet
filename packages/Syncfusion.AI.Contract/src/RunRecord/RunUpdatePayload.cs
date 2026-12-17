namespace Syncfusion.AI.Contract;

/// <summary>
/// The typed payload of a <see cref="RunUpdate"/>. Switch on the sealed subtype;
/// <see cref="RunUpdatePayloads.Read"/> returns it.
/// </summary>
/// <seealso cref="RunStartedPayload"/>
/// <seealso cref="RunRecordPayload"/>
/// <seealso cref="StepStartedPayload"/>
public abstract record RunUpdatePayload
{
    internal RunUpdatePayload() { }
}
