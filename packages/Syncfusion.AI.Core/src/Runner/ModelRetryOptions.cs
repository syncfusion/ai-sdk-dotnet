using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// How the runner retries a model call that fails with a rate-limit, server or timeout error,
/// before the router fails over to
/// the next provider. A provider's <c>Retry-After</c> is used as the wait, capped by
/// <paramref name="MaxDelay"/>.
/// </summary>
/// <param name="MaxAttempts">
/// Attempts per model call or router hop, the first one included. Default 3. 1 makes one attempt.
/// </param>
/// <param name="InitialDelay">
/// The backoff before the first retry, in milliseconds. It doubles for each later retry. Default
/// 500.
/// </param>
/// <param name="MaxDelay">
/// The longest wait before a retry, and the cap on a provider's <c>Retry-After</c>, in
/// milliseconds. Default 20000.
/// </param>
/// <param name="Jitter">
/// <c>"full"</c> waits a random time from 0 to the backoff; <c>"none"</c> waits the backoff.
/// Default <c>"full"</c>. Same as the TypeScript option.
/// </param>
/// <seealso cref="SfRunner"/>
public sealed record ModelRetryOptions(int MaxAttempts = 3, int InitialDelay = 500, int MaxDelay = 20000, string Jitter = "full");
