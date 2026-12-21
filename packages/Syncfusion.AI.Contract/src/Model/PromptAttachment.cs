namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// A file attached to a prompt.
    /// </summary>
    /// <param name="Name">
    /// File name.
    /// </param>
    /// <param name="MimeType">
    /// MIME type of the file.
    /// </param>
    /// <param name="Data">
    /// File bytes.
    /// </param>
    /// <seealso cref="PromptSubmission"/>
    public sealed record PromptAttachment(
        string Name,
        string MimeType,
        byte[] Data);
}
