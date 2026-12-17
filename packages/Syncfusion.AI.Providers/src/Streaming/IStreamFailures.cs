namespace Syncfusion.AI.Providers;

/// <summary>
/// How a reader reports a failure. The connector supplies the errors so they carry the same codes
/// as the non-streaming path.
/// </summary>
internal interface IStreamFailures
{
    /// <summary>
    /// An error the provider sent inside the stream. <paramref name="status"/> is the HTTP status
    /// it maps to.
    /// </summary>
    Exception ProviderError(int status, string detail);

    /// <summary>
    /// A stream that cannot be read: a broken event, a bad checksum, or arguments that are cut off.
    /// </summary>
    Exception Malformed(string detail);
}
