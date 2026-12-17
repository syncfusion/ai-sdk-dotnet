namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// Ambient user identity propagation scope for downstream DB, REST, and MCP tools.
    /// </summary>
    /// <seealso cref="GuardrailActionKind"/>
    public static class TenantIdentityScope
    {
        private static readonly AsyncLocal<TenantIdentityContext?> CurrentIdentity = new();

        /// <summary>
        /// Gets the identity of the current scope, or <c>null</c> when no scope is active.
        /// </summary>
        /// <seealso cref="TenantIdentityScope"/>
        /// <seealso cref="TenantIdentityContext"/>
        public static TenantIdentityContext? Current => CurrentIdentity.Value;

        /// <summary>
        /// Starts a scope in which tools can read the user's identity.
        /// </summary>
        /// <param name="identity">
        /// The identity to make current.
        /// </param>
        /// <returns>
        /// A handle. Dispose it to restore the previous identity.
        /// </returns>
        /// <example>
        /// <code>
        /// using (TenantIdentityScope.Enter(identity))
        /// {
        ///     // tools running here can read TenantIdentityScope.Current
        /// }
        /// </code>
        /// </example>
        /// <seealso cref="TenantIdentityScope"/>
        /// <seealso cref="TenantIdentityContext"/>
        public static IDisposable Enter(TenantIdentityContext? identity)
        {
            var previous = CurrentIdentity.Value;
            CurrentIdentity.Value = identity;
            return new ScopePopper(previous);
        }

        private sealed class ScopePopper(TenantIdentityContext? previous) : IDisposable
        {
            private bool _disposed;
            public void Dispose()
            {
                if (_disposed) return;
                _disposed = true;
                CurrentIdentity.Value = previous;
            }
        }
    }
}
