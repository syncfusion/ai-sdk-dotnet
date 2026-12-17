using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// Returns the system instructions for one run, so they can depend on the run and its tenant.
/// </summary>
/// <remarks>
/// <see cref="SfRunner.InstructionsProvider"/> calls it once per run when no fixed
/// <see cref="SfRunner.Instructions"/> text applies.
/// </remarks>
/// <param name="context">
/// The run the instructions are for.
/// </param>
/// <param name="cancellationToken">
/// Cancels the lookup.
/// </param>
/// <returns>
/// The instructions text.
/// </returns>
/// <seealso cref="InstructionsContext"/>
public delegate ValueTask<string> InstructionsProvider(InstructionsContext context, CancellationToken cancellationToken);
