namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// Who wrote a <see cref="RunMessage"/>.
    /// </summary>
    /// <seealso cref="RunMessage"/>
    public enum RunMessageKind
    {
        /// <summary>
        /// A message from the end user.
        /// </summary>
        /// <seealso cref="RunMessageKind"/>
        /// <seealso cref="RunMessage"/>
        User,
        /// <summary>
        /// A message from the model.
        /// </summary>
        /// <seealso cref="RunMessageKind"/>
        /// <seealso cref="RunMessage"/>
        Assistant,
        /// <summary>
        /// A tool result returned to the model.
        /// </summary>
        /// <seealso cref="RunMessageKind"/>
        /// <seealso cref="RunMessage"/>
        Tool,
    }
}
