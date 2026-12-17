namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// A list that compares equal to another list with the same items in the same order.
    /// </summary>
    /// <remarks>
    /// Records compare list properties by reference. Using this type lets run records compare by
    /// content.
    /// </remarks>
    /// <typeparam name="T">
    /// The item type.
    /// </typeparam>
    /// <param name="values">
    /// The items.
    /// </param>
    /// <seealso cref="JsonWireFormat"/>
    public sealed class JsonValueList<T>(IEnumerable<T> values) : List<T>(values)
    {
        /// <summary>
        /// Checks whether another list has the same items in the same order.
        /// </summary>
        /// <param name="other">
        /// The list to compare with, or <c>null</c>, which is never equal.
        /// </param>
        /// <returns>
        /// <c>true</c> if the lists are equal.
        /// </returns>
        /// <seealso cref="JsonValueList{T}"/>
        public bool Equals(JsonValueList<T>? other) =>
            other is not null && Count == other.Count && this.SequenceEqual(other);

        /// <inheritdoc/>
        public override bool Equals(object? obj) => Equals(obj as JsonValueList<T>);

        /// <inheritdoc/>
        public override int GetHashCode()
        {
            var hash = new HashCode();
            foreach (var value in this)
                hash.Add(value);
            return hash.ToHashCode();
        }
    }
}
