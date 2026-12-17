using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// Asks the model for follow-up prompts after the final answer. One extra model call
/// with no tools, sent only
/// the last prompt and the answer. On any failure the run record simply has no suggestions.
/// </summary>
/// <param name="Count">
/// The most prompts to keep, 1 to 10. Default: 3.
/// </param>
/// <param name="Timeout">
/// How long to wait for the call. Default: <c>null</c>, which means 3 seconds.
/// </param>
/// <seealso cref="SfRunner"/>
public sealed record FollowUpSuggestionsOptions(int Count = 3, TimeSpan? Timeout = null);
