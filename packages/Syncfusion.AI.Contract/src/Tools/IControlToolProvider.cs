namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// Supplies the tools and state snapshot of one UI control.
    /// </summary>
    /// <seealso cref="ToolKind.ControlAction"/>
    public interface IControlToolProvider
    {
        /// <summary>
        /// Gets the identifier of the control.
        /// </summary>
        /// <seealso cref="IControlToolProvider"/>
        string ControlId { get; }
        /// <summary>
        /// Gets the control type, such as <c>Grid</c> or <c>Kanban</c>. Defaults to <c>Control</c>.
        /// </summary>
        /// <seealso cref="IControlToolProvider"/>
        string ControlType => "Control";
        /// <summary>
        /// Returns the tools this control exposes, each with its handler.
        /// </summary>
        /// <returns>
        /// A list of tool declarations and their handlers.
        /// </returns>
        /// <seealso cref="IControlToolProvider"/>
        /// <seealso cref="ControlTool"/>
        IReadOnlyList<ControlTool> GetTools();
        /// <summary>
        /// Returns the control's current state for checkpointing.
        /// </summary>
        /// <returns>
        /// An opaque snapshot that can be passed to <see cref="RestoreCheckpointAsync"/>.
        /// </returns>
        /// <seealso cref="IControlToolProvider"/>
        object GetContextSnapshot();
        /// <summary>
        /// Returns a hash of the control's current state, or <c>null</c> when the control does not
        /// track one.
        /// </summary>
        /// <returns>
        /// The state hash, or <c>null</c>.
        /// </returns>
        /// <seealso cref="IControlToolProvider"/>
        string? GetStateHash() => null;
        /// <summary>
        /// Captures a checkpoint of the control's state before a change, or <c>null</c> when the
        /// control does not support it.
        /// </summary>
        /// <param name="cancellationToken">
        /// A token that cancels the capture.
        /// </param>
        /// <returns>
        /// The checkpoint, or <c>null</c>.
        /// </returns>
        /// <seealso cref="IControlToolProvider"/>
        Task<object?> CaptureCheckpointAsync(CancellationToken cancellationToken = default) => Task.FromResult<object?>(null);
        /// <summary>
        /// Restores the control to a snapshot taken by <see cref="GetContextSnapshot"/>.
        /// </summary>
        /// <param name="snapshot">
        /// The snapshot to restore.
        /// </param>
        /// <param name="cancellationToken">
        /// Cancels the restore.
        /// </param>
        /// <remarks>
        /// The default implementation does nothing.
        /// </remarks>
        /// <seealso cref="IControlToolProvider"/>
        Task RestoreCheckpointAsync(object snapshot, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
